using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

namespace WiimoteGun.Service
{
    public class PipeServer
    {
        private const string PIPE_NAME = "WiimoteGunService";
        private const int MaxCommandLength = 4096;
        private const int StopJoinTimeoutMs = 2000;
        private const int UnblockConnectTimeoutMs = 1000;
        private const int CrashCleanupGraceMs = 7000;
        private const int ControlledExitCleanupDelayMs = 2000;

        private Thread _serverThread;
        private Thread _clientWatcherThread;
        private readonly object _clientLock = new object();
        private readonly ManualResetEventSlim _stopEvent = new ManualResetEventSlim(false);
        private PipeClientIdentity _registeredIdentity;
        private int _lifecycleVersion;

        public void Start()
        {
            _stopEvent.Reset();
            _serverThread = new Thread(ServerLoop);
            _serverThread.IsBackground = true;
            _serverThread.Start();
            
            // EN: Start client watcher thread / FR: Démarrer le thread de surveillance client
            _clientWatcherThread = new Thread(ClientWatcherLoop);
            _clientWatcherThread.IsBackground = true;
            _clientWatcherThread.Start();
            DriverController.Log("[ClientWatcher] Thread started.");

            // [V55v] EN: Start the crash/hang watchdog (monitors the registered client,
            // restarts WiimoteGun as the interactive user on crash or UI freeze).
            // FR: Démarrer le chien de garde de crash/gel (surveille le client enregistré,
            // relance WiimoteGun en utilisateur interactif en cas de crash ou de gel UI).
            CrashWatchdog.Start();
        }

        public void Stop()
        {
            // [V57d] EN: Stop the UMDF2/HIDMaestro host with the service (no orphan devices)
            //     FR: Stopper l'hôte UMDF2/HIDMaestro avec le service (pas de périphériques orphelins)
            try { HmHostSupervisor.EnsureStopped("service stop"); } catch { }

            _stopEvent.Set();

            // EN: Unblock a pending WaitForConnection with a local dummy client, then
            //     join the loops. Thread.Abort is intentionally avoided: it cannot leave
            //     pipe handles, process watchers and the controlled service state safe.
            //     FR: Débloquer un WaitForConnection avec un client local factice, puis
            //     joindre les boucles. Thread.Abort est volontairement évité : il ne
            //     garantit ni les handles de pipe, ni la surveillance, ni l'état du service.
            UnblockServerConnection();

            if (_serverThread != null && _serverThread.IsAlive)
                _serverThread.Join(StopJoinTimeoutMs);
            if (_clientWatcherThread != null && _clientWatcherThread.IsAlive)
                _clientWatcherThread.Join(StopJoinTimeoutMs);
        }

        private void UnblockServerConnection()
        {
            int unblockTimeoutMs = StopJoinTimeoutMs + UnblockConnectTimeoutMs;

            try
            {
                Task.Run(() =>
                {
                    try
                    {
                        using (var client = new NamedPipeClientStream(".", PIPE_NAME, PipeDirection.InOut))
                        {
                            client.Connect(UnblockConnectTimeoutMs);
                        }
                    }
                    catch
                    {
                    }
                }).Wait(unblockTimeoutMs);
            }
            catch
            {
            }
        }

        private void ServerLoop()
        {
            while (!_stopEvent.IsSet)
            {
                try
                {
                    // Only LocalSystem and interactive users may open the pipe. The registered
                    // client identity is checked again for every command.
                    PipeSecurity ps = new PipeSecurity();
                    ps.AddAccessRule(new PipeAccessRule(
                        new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                        PipeAccessRights.ReadWrite, AccessControlType.Allow));
                    ps.AddAccessRule(new PipeAccessRule(
                        new SecurityIdentifier(WellKnownSidType.InteractiveSid, null),
                        PipeAccessRights.ReadWrite, AccessControlType.Allow));

                    using (NamedPipeServerStream pipeServer = new NamedPipeServerStream(PIPE_NAME, PipeDirection.InOut, 1, PipeTransmissionMode.Message, PipeOptions.None, 1024, MaxCommandLength, ps))
                    {
                        pipeServer.WaitForConnection();
                        if (_stopEvent.IsSet)
                            break;

                        string command;
                        using (StreamReader sr = new StreamReader(pipeServer, System.Text.Encoding.UTF8, false, 1024, true))
                        {
                            command = sr.ReadLine();
                        }

                        string response;
                        if (string.IsNullOrEmpty(command))
                        {
                            response = null;
                        }
                        else if (command.Length > MaxCommandLength)
                        {
                            DriverController.Log("[Pipe] Rejected oversized command.");
                            response = "ERR COMMAND_TOO_LONG";
                        }
                        else
                        {
                            PipeClientIdentity client;
                            string identityReason;
                            if (!PipeClientIdentity.TryCapture(pipeServer, out client, out identityReason))
                            {
                                DriverController.Log("[Pipe] Rejected unauthorized or inaccessible client: " + (identityReason ?? "unknown reason"));
                                response = "ERR FORBIDDEN";
                            }
                            else
                            {
                                response = ProcessAuthorizedCommand(command.Trim(), client);
                            }
                        }

                        if (response != null)
                        {
                            try
                            {
                                byte[] payload = System.Text.Encoding.UTF8.GetBytes(response + "\r\n");
                                pipeServer.Write(payload, 0, payload.Length);
                                pipeServer.Flush();
                            }
                            catch { }
                        }
                    }
                }
                catch (Exception ex)
                {
                    DriverController.Log("Pipe Error: " + ex.Message);
                    _stopEvent.Wait(2000);
                }
            }
        }

        /// <summary>
        /// EN: Watch for client process exit and trigger cleanup.
        /// FR: Surveiller la sortie du processus client et déclencher le nettoyage.
        /// </summary>
        private void ClientWatcherLoop()
        {
            while (!_stopEvent.IsSet)
            {
                try
                {
                    PipeClientIdentity registered;
                    int observedVersion;
                    lock (_clientLock)
                    {
                        registered = _registeredIdentity;
                        observedVersion = _lifecycleVersion;
                    }
                    int pid = registered == null ? 0 : registered.Pid;

                    if (pid > 0)
                    {
                        try
                        {
                            using (Process clientProcess = Process.GetProcessById(pid))
                            {
                                // Process exists, continue monitoring
                            }
                        }
                        catch (ArgumentException)
                        {
                            DriverController.Log($"[ClientWatcher] Client process {pid} exited; waiting {CrashCleanupGraceMs}ms for watchdog re-registration before cleanup.");
                            if (_stopEvent.Wait(CrashCleanupGraceMs)) return;

                            lock (_clientLock)
                            {
                                if (_lifecycleVersion != observedVersion || _registeredIdentity != null)
                                {
                                    DriverController.Log($"[ClientWatcher] Crash cleanup cancelled: a new client registered for PID {pid}.");
                                    continue;
                                }
                                _registeredIdentity = null;
                            }

                            DriverController.Log($"[ClientWatcher] No replacement client for PID {pid}; triggering COL03 cleanup.");
                            DriverController.RemoveMouseForAllPlayers();
                            if (IsCleanupCancelled(observedVersion))
                            {
                                DriverController.Log("[ClientWatcher] Remaining crash cleanup cancelled after mouse phase.");
                                continue;
                            }
                            DriverController.RemoveGamepadForAllPlayers();

                            if (!IsCleanupCancelled(observedVersion))
                                HmHostSupervisor.EnsureStopped("client crash");
                            else
                                DriverController.Log("[ClientWatcher] HmHost stop cancelled: a replacement client registered during cleanup.");
                        }
                    }

                    _stopEvent.Wait(2000);
                }
                catch (Exception ex)
                {
                    DriverController.Log("ClientWatcher Error: " + ex.Message);
                    _stopEvent.Wait(5000);
                }
            }
        }

        private void ScheduleControlledExitCleanup(int cleanupVersion)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    if (_stopEvent.Wait(ControlledExitCleanupDelayMs) || IsCleanupCancelled(cleanupVersion))
                    {
                        DriverController.Log("[ClientWatcher] Controlled-exit cleanup cancelled: a client registered again.");
                        return;
                    }

                    DriverController.Log("[ClientWatcher] Real exit confirmed. Cleaning up all virtual devices...");
                    DriverController.RemoveMouseForAllPlayers();
                    if (IsCleanupCancelled(cleanupVersion))
                    {
                        DriverController.Log("[ClientWatcher] Remaining exit cleanup cancelled after mouse phase.");
                        return;
                    }
                    DriverController.RemoveGamepadForAllPlayers();
                    if (!IsCleanupCancelled(cleanupVersion))
                        HmHostSupervisor.EnsureStopped("client exit");
                    else
                        DriverController.Log("[ClientWatcher] HmHost stop cancelled: a client registered during exit cleanup.");
                }
                catch (Exception ex)
                {
                    DriverController.Log("[ClientWatcher] Controlled-exit cleanup error: " + ex.Message);
                }
            });
        }

        private bool IsCleanupCancelled(int observedVersion)
        {
            lock (_clientLock)
            {
                return _lifecycleVersion != observedVersion || _registeredIdentity != null;
            }
        }

        // [V57d] EN: Returns a one-line response for commands that need one
        //     (HM_ACTIVATE / HM_DEACTIVATE / HM_STATUS), or null for the legacy
        //     one-way commands (backward compatible with the existing app).
        //     FR: Retourne une réponse en une ligne pour les commandes qui en
        //     ont besoin (HM_*), ou null pour les commandes historiques à sens
        //     unique (rétrocompatible avec l'app existante).
        private string ProcessAuthorizedCommand(string command, PipeClientIdentity client)
        {
            try
            {
                DriverController.Log("Service received command: " + command);

                               // EN: Handle REGISTER_CLIENT:PID command. The declared PID must
                //     equal the PID actually captured from the named pipe and the client
                //     process must be the expected WiimoteGun.exe.
                //     FR: Gérer la commande REGISTER_CLIENT:PID. Le PID déclaré doit égaler
                //     le PID réellement capturé sur le pipe nommé et le processus client
                //     doit être le WiimoteGun.exe attendu.
                if (command.StartsWith("REGISTER_CLIENT:", StringComparison.OrdinalIgnoreCase))
                {
                    string pidStr = command.Substring("REGISTER_CLIENT:".Length).Trim();
                    int pid;
                    bool pidParsed = int.TryParse(pidStr, out pid);
                    if (!pidParsed || pid != client.Pid || !client.IsExpectedClient)
                    {
                        DriverController.Log($"[Pipe] Rejected unauthorized or malformed client registration (declared='{pidStr}', actual={client.Pid}).");
                        return "ERR FORBIDDEN";
                    }

                    lock (_clientLock)
                    {
                        _registeredIdentity = client;
                        _lifecycleVersion++;
                    }

                    // EN: Reset enabled players list when new client connects (fresh session)
                    // FR: Réinitialiser la liste des joueurs activés quand un nouveau client se connecte (nouvelle session)
                    DriverController.ResetEnabledPlayers();

                    // [V55v] EN: Arm the crash/hang watchdog for this real client
                    // FR: [V55v] Armer le chien de garde de crash/gel pour ce client réel
                    CrashWatchdog.OnClientRegistered(client);
                    HmHostSupervisor.RegisterClient(client);

                    DriverController.Log($"[ClientWatcher] Successfully registered client PID: {pid}");
                    return "OK";
                }

                // EN: Every other command requires an existing registered real client.
                // FR: Toute autre commande exige un client réel déjà enregistré.
                PipeClientIdentity registeredIdentity;
                lock (_clientLock)
                {
                    registeredIdentity = _registeredIdentity;
                }

                if (registeredIdentity == null || !registeredIdentity.Matches(client))
                {
                    DriverController.Log("[Pipe] Rejected command from an unregistered or mismatched client.");
                    return "ERR FORBIDDEN";
                }

                // EN: Handle UNREGISTER_CLIENT command (clean shutdown)
                // FR: Gérer la commande UNREGISTER_CLIENT (arrêt propre)
                if (command.StartsWith("UNREGISTER_CLIENT", StringComparison.OrdinalIgnoreCase))
                {
                    bool isRestart = command.Contains(":RESTART");
                    int previousPid;
                    int cleanupVersion;

                    lock (_clientLock)
                    {
                        previousPid = registeredIdentity.Pid;
                        _registeredIdentity = null;
                        cleanupVersion = ++_lifecycleVersion;
                    }

                    // [V55v] EN: Deliberate exit — disarm the crash watchdog (never
                    //     restart a clean shutdown or a controlled update restart).
                    //     FR: [V55v] Sortie volontaire — désarmer le chien de garde de crash
                    //     (ne jamais relancer un arrêt propre ou un redémarrage contrôlé).
                    CrashWatchdog.OnClientUnregistered(isRestart, registeredIdentity);
                    HmHostSupervisor.UnregisterClient(previousPid);

                    DriverController.Log($"[ClientWatcher] Unregistered client PID: {previousPid} (clean shutdown requested, restart={isRestart})");

                    if (!isRestart)
                        ScheduleControlledExitCleanup(cleanupVersion);

                    return "OK UNREGISTERED";
                }

                switch (command.ToUpper())
                {
                    case "ENABLE_P1": RoutePlayerEnable(1); break;
                    case "DISABLE_P1": RoutePlayerDisable(1); break;
                    case "ENABLE_P2": RoutePlayerEnable(2); break;
                    case "DISABLE_P2": RoutePlayerDisable(2); break;
                    case "ENABLE_P3": RoutePlayerEnable(3); break;
                    case "DISABLE_P3": RoutePlayerDisable(3); break;
                    case "ENABLE_P4": RoutePlayerEnable(4); break;
                    case "DISABLE_P4": RoutePlayerDisable(4); break;
                    // EN: Cleanup unwanted VMulti collections (COL01, COL02, COL04, COL05, COL06)
                    // FR: Nettoyer les collections VMulti non désirées
                    case "CLEANUP_VMULTI": DriverController.CleanupUnwantedCollections(); break;

                    // [V57k] EN: The app consumed the ShowSetupWizardPending flag written by
                    //     UpdateService.ps1 (pre-3.0.0.24 -> 3.0.0.24+ update): the SYSTEM
                    //     service clears it here (the non-admin app cannot write HKLM).
                    //     FR: L'app a consommé le flag ShowSetupWizardPending écrit par
                    //     UpdateService.ps1 (update pré-3.0.0.24 -> 3.0.0.24+) : le service
                    //     SYSTEM l'efface ici (l'app non-admin ne peut pas écrire HKLM).
                    case "WIZARD_ACK": HmHostSupervisor.ClearSetupWizardPending(); break;

                    // [V55] EN: Reset Bluetooth adapter (disable then re-enable) to unstick the BT stack.
                    // FR: Réinitialiser l'adaptateur Bluetooth (désactiver puis réactiver) pour débloquer la pile BT.
                    case "BT_RESET":
                        bool resetOk = DriverController.ResetBluetoothAdapter();
                        DriverController.Log($"[BT-Reset] Result via pipe command: {(resetOk ? "DONE" : "SKIPPED (cooldown)")}");
                        break;

                    // EN: Remove (hide) COL03 mouse for specific players or all
                    //     [V57h] When the UMDF2 host is active, the per-player REMOVE routes
                    //     to HIDE_MOUSE_P (device swapped to keyboard-only, vmulti COL03
                    //     parity: the mouse disappears, the keyboard stays) instead of the
                    //     vmulti devcon path.
                    //     FR: Supprimer (masquer) la souris COL03 pour joueurs spécifiques
                    //     ou tous. [V57h] Quand l'hôte UMDF2 est actif, le REMOVE par
                    //     joueur route vers HIDE_MOUSE_P (device échangé en clavier-seul,
                    //     parité COL03 vmulti : la souris disparaît, le clavier reste) au
                    //     lieu du chemin vmulti devcon.
                    case "REMOVE_MOUSE_ALL": RouteRemoveAll(); break;
                    case "REMOVE_MOUSE_P1": RouteMouseRemove(1); break;
                    case "REMOVE_MOUSE_P2": RouteMouseRemove(2); break;
                    case "REMOVE_MOUSE_P3": RouteMouseRemove(3); break;
                    case "REMOVE_MOUSE_P4": RouteMouseRemove(4); break;

                    // EN: Enable/Remove Col06 gamepad for specific players.
                    //     [V57g] When the UMDF2 host is active these create/dispose the
                    //     player's HIDMaestro gamepad device instead (api from the
                    //     ":DINPUT|:XINPUT" suffix; the unsuffixed legacy form defaults
                    //     to DINPUT). The vmulti devcon path only runs when HmHost is
                    //     not active.
                    //     FR: Activer/Supprimer le gamepad Col06 pour joueurs spécifiques.
                    //     [V57g] Quand l'hôte UMDF2 est actif, ces commandes créent/
                    //     suppriment le device gamepad HIDMaestro du joueur à la place
                    //     (api depuis le suffixe « :DINPUT|:XINPUT » ; la forme legacy
                    //     sans suffixe vaut DINPUT). Le chemin vmulti devcon ne s'applique
                    //     que si HmHost n'est pas actif.
                    case "ENABLE_GAMEPAD_P1": RouteGamepadEnable(1, "DINPUT"); break;
                    case "ENABLE_GAMEPAD_P2": RouteGamepadEnable(2, "DINPUT"); break;
                    case "ENABLE_GAMEPAD_P3": RouteGamepadEnable(3, "DINPUT"); break;
                    case "ENABLE_GAMEPAD_P4": RouteGamepadEnable(4, "DINPUT"); break;
                    case "REMOVE_GAMEPAD_P1": RouteGamepadDisable(1); break;
                    case "REMOVE_GAMEPAD_P2": RouteGamepadDisable(2); break;
                    case "REMOVE_GAMEPAD_P3": RouteGamepadDisable(3); break;
                    case "REMOVE_GAMEPAD_P4": RouteGamepadDisable(4); break;

                    // [V57d] EN: UMDF2/HIDMaestro virtual input lifecycle. Delegated to the
                    //     HmHost supervisor, which spawns/stops the .NET 10 host process
                    //     (SYSTEM child, no UAC ever). These are the only pipe commands
                    //     that get a response line.
                    //     FR: Cycle de vie de l'entrée virtuelle UMDF2/HIDMaestro. Délégué
                    //     au superviseur HmHost, qui lance/arrête le processus hôte .NET 10
                    //     (enfant SYSTEM, jamais d'UAC). Seules commandes du pipe qui
                    //     reçoivent une ligne de réponse.
                    case "HM_ACTIVATE": return HmHostSupervisor.Activate();
                    case "HM_DEACTIVATE": return HmHostSupervisor.Deactivate();
                    case "HM_STATUS": return HmHostSupervisor.Status();
                    default:
                        // EN: Handle REMOVE_MOUSE_EXCEPT:1,2 format
                        // FR: Gérer le format REMOVE_MOUSE_EXCEPT:1,2
                        if (command.ToUpper().StartsWith("REMOVE_MOUSE_EXCEPT:"))
                        {
                            string players = command.Substring("REMOVE_MOUSE_EXCEPT:".Length);
                            RouteRemoveExcept(players);
                        }
                        // [V57g] EN: Suffixed gamepad commands from the UMDF2-capable app:
                        //     ENABLE_GAMEPAD_P<n>:DINPUT|XINPUT (the api travels with the
                        //     command because only the app knows the player's profile
                        //     checkbox / the modal swap state).
                        //     FR: Commandes gamepad avec suffixe depuis l'app compatible
                        //     UMDF2 : ENABLE_GAMEPAD_P<n>:DINPUT|XINPUT (l'api voyage avec
                        //     la commande car seule l'app connaît la case profil du
                        //     joueur / l'état de la bascule de la modale).
                        else if (command.ToUpper().StartsWith("ENABLE_GAMEPAD_P"))
                        {
                            int player;
                            string api;
                            if (TryParseGamepadCommand(command, "ENABLE_GAMEPAD_P", out player, out api))
                                RouteGamepadEnable(player, api);
                        }
                        break;
                }

                // [V57d] EN/FR: legacy commands stay one-way (no response)
                return null;
            }
            catch (Exception ex)
            {
                DriverController.Log("Error processing command: " + ex.Message);
                return "ERR " + ex.Message;
            }
        }

        // ------------------------------------------------------------ [V57e] routing

        // [V57e] EN: When the UMDF2/HIDMaestro host is active it owns the virtual devices:
        //     player enable/disable/remove commands are routed to HmHost, which CREATES
        //     or DISPOSES the player's device on demand (stable identity, devices exist
        //     ONLY for connected wiimotes - exactly like the vmulti enable/disable flow).
        //     Otherwise the legacy vmulti devcon path applies unchanged.
        //     FR: Quand l'hôte UMDF2/HIDMaestro est actif il possède les périphériques
        //     virtuels : les commandes joueur sont routées vers HmHost, qui CRÉE ou
        //     SUPPRIME le device du joueur à la demande (identité stable, les devices
        //     n'existent QUE pour les wiimotes connectées - exactement comme le flux
        //     enable/disable vmulti). Sinon le chemin historique vmulti devcon s'applique.
        private static void RoutePlayerEnable(int player)
        {
            if (HmHostSupervisor.IsActive()) HmHostSupervisor.EnablePlayer(player);
            else DriverController.EnablePlayer(player);
        }

        private static void RoutePlayerDisable(int player)
        {
            if (HmHostSupervisor.IsActive()) HmHostSupervisor.DisablePlayer(player);
            else DriverController.DisablePlayer(player);
        }

        private static void RouteRemoveAll()
        {
            if (HmHostSupervisor.IsActive()) HmHostSupervisor.DisableAllPlayers();
            else DriverController.RemoveMouseForAllPlayers();
        }

        private static void RouteRemoveExcept(string players)
        {
            if (HmHostSupervisor.IsActive()) HmHostSupervisor.DisableExceptPlayers(players);
            else DriverController.RemoveMouseExceptPlayers(players);
        }

        // [V57h] EN: Per-player mouse removal. UMDF2: HIDE_MOUSE_P (kb-only swap - the
        //     mouse disappears from the system, the keyboard keeps working, exactly like
        //     vmulti hiding COL03 while keeping COL02). VMulti: the legacy devcon path.
        //     FR: Suppression souris par joueur. UMDF2 : HIDE_MOUSE_P (échange kb-seul -
        //     la souris disparaît du système, le clavier continue de fonctionner,
        //     exactement comme vmulti masquant COL03 en gardant COL02). VMulti : le
        //     chemin devcon legacy.
        private static void RouteMouseRemove(int player)
        {
            if (HmHostSupervisor.IsActive()) HmHostSupervisor.HideMouse(player);
            else DriverController.RemoveMouseForPlayer(player);
        }

        // [V57g] EN: Gamepad enable/disable follows the same routing rule as the player
        //     devices: HmHost owns them while active (created only while the wiimote is
        //     in GamePad mode, swapped DInput<->XInput at a stable identity), otherwise
        //     the vmulti Col06 devcon path applies. The api string is normalized by the
        //     supervisor; the vmulti branch ignores it.
        //     FR: L'activation/désactivation gamepad suit la même règle de routage que
        //     les devices joueur : HmHost les possède quand il est actif (créés
        //     seulement tant que la wiimote est en mode GamePad, swap DInput<->XInput
        //     à identité stable), sinon le chemin vmulti Col06 devcon s'applique. La
        //     chaîne api est normalisée par le superviseur ; la branche vmulti
        //     l'ignore.
        private static void RouteGamepadEnable(int player, string api)
        {
            if (HmHostSupervisor.IsActive()) HmHostSupervisor.EnableGamepad(player, api);
            else DriverController.EnableGamepadForPlayer(player);
        }

        private static void RouteGamepadDisable(int player)
        {
            if (HmHostSupervisor.IsActive()) HmHostSupervisor.DisableGamepad(player);
            else DriverController.RemoveGamepadForPlayer(player);
        }

        // [V57g] EN: Parse "ENABLE_GAMEPAD_P<n>[:DINPUT|XINPUT]" (api optional,
        //     DINPUT default - the unsuffixed form keeps the legacy vmulti flow
        //     meaning). Returns false on a malformed player number.
        //     FR: Analyse « ENABLE_GAMEPAD_P<n>[:DINPUT|XINPUT] » (api optionnelle,
        //     DINPUT par défaut - la forme sans suffixe conserve le sens du flux
        //     legacy vmulti). Renvoie faux si le numéro de joueur est mal formé.
        private static bool TryParseGamepadCommand(string command, string prefix, out int player, out string api)
        {
            player = 0;
            api = "DINPUT";
            try
            {
                string rest = command.Substring(prefix.Length);
                int colon = rest.IndexOf(':');
                string playerPart = colon >= 0 ? rest.Substring(0, colon) : rest;
                string apiPart = colon >= 0 ? rest.Substring(colon + 1) : "";
                if (!int.TryParse(playerPart, out player) || player < 1 || player > 4)
                    return false;
                if (apiPart.Trim().Equals("XINPUT", StringComparison.OrdinalIgnoreCase))
                    api = "XINPUT";
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
