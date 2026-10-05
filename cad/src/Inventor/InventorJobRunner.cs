using Inventor;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Red de seguridad para la generación de planos en volumen: Inventor 2027 puede morir con un
/// crash nativo (<c>ACCESS_VIOLATION</c> dentro de su propio motor <c>SM.dll</c>, ver
/// CONTEXTO_PROYECTO.md §5) tras un rato de automatización COM sostenida, sin que sea un bug
/// arreglable desde este proyecto. En vez de perder toda la ejecución cuando eso ocurre,
/// <see cref="RunResilient"/> detecta que Inventor ha dejado de responder, lo relanza y reintenta
/// el mismo job (pieza/estructura/conjunto) con la instancia nueva — así un crash a mitad de
/// tubería se convierte en un parón temporal de un job, no en perder el resto de la ejecución.
/// </summary>
public class InventorJobRunner
{
    private const int MaxRelaunches = 3;
    private const int MaxTransientRetries = 3;

    /// <summary>
    /// Umbral de WorkingSet de Inventor.exe (bytes) a partir del cual se fuerza un reinicio
    /// preventivo ANTES del siguiente job (incidencia 2026-07-15: la RAM crece durante toda la
    /// ejecución y no baja al cerrar documentos — Inventor retiene cachés y heap fragmentado que
    /// solo un reinicio devuelve, ver INVENTOR_BUGS.md §Memoria). Complementa a
    /// <c>--restart-every N</c>: aquel corta por RECUENTO de planos; este, por consumo REAL —
    /// mejor disparador cuando el tamaño de los modelos varía mucho. 0 = desactivado. MUTABLE
    /// con la misma disciplina que los interruptores del binder (default vigente: 8 GB).
    /// </summary>
    public static long MaxInventorWorkingSetBytes = 8L * 1024 * 1024 * 1024;

    private readonly InventorConnector _connector;
    private readonly Action<string> _log;

    public InventorJobRunner(InventorConnector connector, Action<string> log)
    {
        _connector = connector;
        _log = log;
    }

    public Application Application => _connector.Application!;

    /// <summary>
    /// Ejecuta <paramref name="job"/> con la instancia actual de Inventor. Si falla, comprueba
    /// si Inventor sigue vivo con una llamada trivial: si también falla, se asume que el proceso
    /// ha muerto, se relanza y se reintenta el MISMO job con la instancia nueva (hasta
    /// <see cref="MaxRelaunches"/> veces).
    /// <para>
    /// Si Inventor sigue vivo, no es el crash conocido — pero puede seguir siendo un fallo
    /// transitorio: se ha observado en ejecución real que llamadas COM sueltas (p.ej.
    /// <c>Documents.Add</c> creando el documento de plano de una pieza) pueden fallar de forma
    /// intermitente con Inventor vivo y sin ningún patrón claro — la misma pieza, en la misma
    /// ejecución, puede fallar varias veces seguidas y luego funcionar sin cambiar nada (visto
    /// en ejecución real: 5 fallos consecutivos de <c>Documents.Add</c> con
    /// <c>E_INVALIDARG</c>, seguidos de un éxito normal en la siguiente pieza). Es la misma
    /// inestabilidad general de esta instalación de Inventor bajo automatización COM sostenida
    /// (ver CONTEXTO_PROYECTO.md §5), solo que manifestada como fallo puntual de una llamada en
    /// vez de como crash del proceso completo. Por eso se conceden hasta
    /// <see cref="MaxTransientRetries"/> reintentos en la misma sesión (sin relanzar Inventor),
    /// con una pausa creciente entre cada uno.
    /// </para>
    /// <para>
    /// <b>Último recurso (2026-07-06):</b> si se agotan los reintentos transitorios y la
    /// comprobación trivial sigue diciendo que Inventor está "vivo", ya no se da el job por
    /// perdido directamente — se fuerza un relanzamiento completo de todos modos, reutilizando el
    /// mismo presupuesto de <see cref="MaxRelaunches"/>. Motivo: en ejecución real se ha visto un
    /// job fallar 4 veces seguidas "con Inventor vivo" según <see cref="IsInventorAlive"/>, y muy
    /// poco después el siguiente job encontrar a Inventor realmente muerto (RPC no disponible) —
    /// la comprobación trivial (<c>Application.SoftwareVersion</c>) puede seguir respondiendo
    /// aunque la sesión esté ya internamente degradada de cara a operaciones más pesadas
    /// (<c>SaveAs</c>, <c>Documents.Add</c>...). Aislado con miniproyecto de consola: la misma
    /// estructura que fallaba repetidamente en una sesión larga se generó sin problema en una
    /// sesión de Inventor recién arrancada — de ahí que forzar una sesión limpia sea una
    /// recuperación razonable antes de dar el job por fallido de verdad, no solo cuando Inventor
    /// ha muerto de forma detectable.
    /// </para>
    /// </summary>
    public void RunResilient(string description, Action<Application> job)
    {
        var relaunches = 0;
        var transientRetries = 0;

        // Health check pre-job: Inventor puede morir DESPUÉS de completar el job anterior
        // (visto en ejecución real, 14142-9077-301 runs _134047/_135059: P004 guardó bien y la
        // sesión amaneció muerta al abrir P005, y de nuevo en P006 — cadena de relanzamientos).
        // Sin esta comprobación, el job nuevo quema un intento entero (abrir documento → RPC
        // caído → catch → relanzar) solo para descubrir el cadáver. La llamada trivial cuesta
        // milisegundos y NO consume presupuesto del job: una sesión muerta heredada no es culpa
        // de este job.
        if (!IsInventorAlive())
        {
            _log($"[InventorJobRunner] La sesión de Inventor está muerta antes de empezar " +
                 $"'{description}' — relanzamiento preventivo (no consume presupuesto del job)...");
            RelaunchInventor();
        }
        // Guardia de MEMORIA (2026-07-15): mismo momento seguro (entre jobs, sin documento
        // abierto) que la comprobación de vida. Una sesión que ya ocupa más del umbral está
        // degradándose (la RAM retenida no vuelve al cerrar documentos) — cortar aquí es un
        // reinicio planificado; esperar es un 0x800706BA a mitad del siguiente job. La línea
        // [Memoria] se emite SIEMPRE (medir antes de optimizar): grep '[Memoria]' sobre el
        // corrida.log dibuja la curva de consumo de toda la sesión.
        else if (MaxInventorWorkingSetBytes > 0)
        {
            var workingSet = CurrentInventorWorkingSetBytes();
            _log($"[Memoria] Inventor {workingSet / (1024.0 * 1024 * 1024):F2} GB antes de '{description}'.");
            if (workingSet > MaxInventorWorkingSetBytes)
            {
                _log($"[InventorJobRunner] Inventor supera el umbral de memoria " +
                     $"({MaxInventorWorkingSetBytes / (1024.0 * 1024 * 1024):F1} GB) antes de " +
                     $"'{description}' — reinicio preventivo por memoria.");
                RelaunchInventor();
            }
        }

        // Bucle sin límite de iteraciones propio: cada catch tiene su propio presupuesto y
        // decide si atrapar la excepción vía su condición `when`. En cuanto todos los
        // presupuestos se agotan, ningún `when` coincide y la excepción se propaga de forma
        // natural — no hace falta (ni conviene) un límite de iteraciones compartido que podría
        // agotarse mientras a alguno de los presupuestos aún le quedase margen.
        while (true)
        {
            try
            {
                job(Application);
                return;
            }
            catch (Exception ex) when (relaunches < MaxRelaunches && !IsInventorAlive())
            {
                relaunches++;
                _log($"[InventorJobRunner] Inventor no responde durante '{description}' ({ex.Message}). " +
                     $"Relanzando (intento {relaunches}/{MaxRelaunches})...");
                RelaunchInventor();
                transientRetries = 0;
            }
            catch (Exception ex) when (transientRetries < MaxTransientRetries)
            {
                transientRetries++;
                var delayMs = 500 * transientRetries;
                _log($"[InventorJobRunner] '{description}' falló con Inventor vivo ({ex.Message}). " +
                     $"Reintentando en la misma sesión ({transientRetries}/{MaxTransientRetries}, " +
                     $"espera {delayMs} ms)...");
                System.Threading.Thread.Sleep(delayMs);
            }
            catch (Exception ex) when (relaunches < MaxRelaunches)
            {
                relaunches++;
                _log($"[InventorJobRunner] '{description}' agotó los reintentos transitorios con " +
                     $"Inventor 'vivo' ({ex.Message}) — la comprobación trivial puede no detectar " +
                     $"una sesión degradada. Forzando un relanzamiento completo como último recurso " +
                     $"({relaunches}/{MaxRelaunches})...");
                RelaunchInventor();
                transientRetries = 0;
            }
            catch (Exception)
            {
                // Presupuestos agotados: el job se da por perdido y la excepción se propaga al
                // llamador (que decide si continúa con el resto de la tubería). Pero si además
                // la sesión quedó muerta (RPC caído), el SIGUIENTE job arrancaría contra una
                // instancia difunta y quemaría uno de sus relanzamientos solo para descubrirlo —
                // visto en ejecución real (14142-9077-301): P002 agotó aquí sus presupuestos y
                // P004 abrió con 'Inventor no responde'. Relanzar ahora, antes de propagar, para
                // que cada job empiece siempre con una sesión sana.
                if (!IsInventorAlive())
                {
                    _log($"[InventorJobRunner] '{description}' se da por perdido y la sesión quedó " +
                         "muerta — relanzando Inventor para que el siguiente job no herede una " +
                         "instancia difunta...");
                    try
                    {
                        RelaunchInventor();
                    }
                    catch (Exception relaunchEx)
                    {
                        _log($"[InventorJobRunner] No se pudo relanzar Inventor tras dar por " +
                             $"perdido '{description}': {relaunchEx.Message}");
                    }
                }

                throw;
            }
        }
    }

    /// <summary>
    /// Reinicio PREVENTIVO de la sesión (mejora 36ª tanda, opt-in vía <c>--restart-every N</c>):
    /// la instalación se degrada bajo automatización COM sostenida (crashes nativos y fallos
    /// intermitentes con Inventor "vivo", ver INVENTOR_BUGS.md §RPC) — reiniciar cada N planos
    /// generados convierte los relanzamientos REACTIVOS (tras perder tiempo en un job fallido)
    /// en un corte planificado entre jobs, cuando no hay ningún documento abierto.
    /// </summary>
    public void RestartSessionPreventively(string reason)
    {
        _log($"[InventorJobRunner] Reinicio preventivo de Inventor ({reason}) — sesión limpia antes de que la actual se degrade.");
        RelaunchInventor();
    }

    // WorkingSet actual del proceso de Inventor más grande (puede haber restos de sesiones
    // anteriores hasta que KillStrayInventorProcesses los barra). Lectura blindada: medir
    // memoria jamás debe tumbar un job.
    private static long CurrentInventorWorkingSetBytes()
    {
        long max = 0;
        foreach (var process in System.Diagnostics.Process.GetProcessesByName("Inventor"))
        {
            try
            {
                process.Refresh();
                max = Math.Max(max, process.WorkingSet64);
            }
            catch { }
        }
        return max;
    }

    private bool IsInventorAlive()
    {
        try
        {
            _ = Application.SoftwareVersion.DisplayVersion;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void RelaunchInventor()
    {
        try { _connector.CloseInventor(); } catch { }
        KillStrayInventorProcesses();

        _connector.StartInventor(visible: true, _log);
        _log($"[InventorJobRunner] Inventor relanzado. Versión: {Application.SoftwareVersion.DisplayVersion}");
    }

    private static void KillStrayInventorProcesses()
    {
        foreach (var process in System.Diagnostics.Process.GetProcessesByName("Inventor"))
        {
            try
            {
                process.Kill();
                process.WaitForExit(5000);
            }
            catch { }
        }
    }
}
