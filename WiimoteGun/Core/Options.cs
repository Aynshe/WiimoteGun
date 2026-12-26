using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Xml.Serialization;
using System.Windows.Forms;
using System.Text;
using System;

namespace WiimoteGun
{
    public enum SpecialAction
    {
        None,
        LeftMouse,
        RightMouse,
        MiddleMouse,
        MouseWheelUp,
        MouseWheelDown
    }

    public class ButtonAction
    {
        [DefaultValue(SpecialAction.None)]
        public SpecialAction Special { get; set; }
        [DefaultValue(Keys.None)]
        public Keys Key { get; set; }

        public ButtonAction()
        {
            Special = SpecialAction.None;
            Key = Keys.None;
        }

        public ButtonAction(SpecialAction special)
        {
            Special = special;
            Key = Keys.None;
        }

        public ButtonAction(Keys key)
        {
            Special = SpecialAction.None;
            Key = key;
        }

        public ButtonAction Clone()
        {
            return new ButtonAction
            {
                Special = this.Special,
                Key = this.Key
            };
        }

        public override string ToString()
        {
            if (Special != SpecialAction.None)
                return Special.ToString();

            if (Key != Keys.None)
                return GetAzertyKeyName(Key);

            return "None";
        }

        /// <summary>
        /// Compact human-readable label for buttons and status badges.
        /// (EN/FR: Libellé court lisible pour les boutons et badges UI.)
        /// </summary>
        public string ToShortString()
        {
            switch (Special)
            {
                case SpecialAction.LeftMouse: return "Left Click";
                case SpecialAction.RightMouse: return "Right Click";
                case SpecialAction.MiddleMouse: return "Middle Click";
                case SpecialAction.MouseWheelUp: return "Wheel Up";
                case SpecialAction.MouseWheelDown: return "Wheel Down";
            }

            if (Key != Keys.None)
                return GetAzertyKeyName(Key);

            return "None";
        }

        /// <summary>
        /// Get AZERTY-friendly display name for a key
        /// (EN/FR: Obtenir nom d'affichage AZERTY pour une touche)
        /// </summary>
        public static string GetAzertyKeyName(Keys key)
        {
            // AZERTY-specific key names showing both characters (normal/Shift)
            // (EN/FR: Noms de touches spécifiques AZERTY montrant les deux caractères)
            bool hasShift = (key & Keys.Shift) == Keys.Shift;
            Keys pureKey = key & Keys.KeyCode;

            switch (pureKey)
            {
                // Number row with AZERTY characters (EN/FR: Rangée chiffres avec caractères AZERTY)
                case Keys.D1: return hasShift ? "1 (Shift)" : "1 (&)";
                case Keys.D2: return hasShift ? "2 (Shift)" : "2 (é)";
                case Keys.D3: return hasShift ? "3 (Shift)" : "3 (\")";
                case Keys.D4: return hasShift ? "4 (Shift)" : "4 (')";
                case Keys.D5: return hasShift ? "5 (Shift)" : "5 (()";
                case Keys.D6: return hasShift ? "6 (Shift)" : "6 (-)";
                case Keys.D7: return hasShift ? "7 (Shift)" : "7 (è)";
                case Keys.D8: return hasShift ? "8 (Shift)" : "8 (_)";
                case Keys.D9: return hasShift ? "9 (Shift)" : "9 (ç)";
                case Keys.D0: return hasShift ? "0 (Shift)" : "0 (à)";
                
                // OEM keys with AZERTY mapping (EN/FR: Touches OEM avec mapping AZERTY)
                case Keys.Oemtilde: return hasShift ? "Tilde (Shift)" : "² (Tilde)";
                case Keys.OemMinus: return hasShift ? "° (Shift)" : ") (°)"; // Right of 0
                case Keys.Oemplus: return hasShift ? "+ (Shift)" : "= (+)";  // Right of )
                case Keys.OemOpenBrackets: return hasShift ? "¨ (Shift)" : "^ (¨)"; // Dead key
                case Keys.OemCloseBrackets: return hasShift ? "£ (Shift)" : "$ (£)";
                case Keys.OemPipe: return hasShift ? "µ (Shift)" : "* (µ)"; // Backslash position
                case Keys.OemSemicolon: return hasShift ? "% (Shift)" : "ù (%)"; // Oem1 = OemSemicolon
                case Keys.OemQuotes: return hasShift ? "² (Shift)" : "' (²)"; // Oem7 = OemQuotes
                case Keys.Oemcomma: return hasShift ? "? (Shift)" : ", (?)";
                case Keys.OemPeriod: return hasShift ? ". (Shift)" : "; (.)";
                case Keys.OemQuestion: return hasShift ? "/ (Shift)" : ": (/)"; // Oem2 = OemQuestion
                case Keys.Oem102: return hasShift ? "> (Shift)" : "< (>)"; // Extra key left of Z on AZERTY
                
                // Modified display for common keys (EN/FR: Affichage modifié pour touches courantes)
                case Keys.Return: return "Enter ↵";
                case Keys.Space: return "Space ⎵";
                case Keys.Back: return "Backspace ⌫";
                case Keys.Tab: return "Tab ⇥";
                case Keys.Escape: return "Escape";
                case Keys.Delete: return "Delete";
                case Keys.Insert: return "Insert";
                case Keys.Home: return "Home";
                case Keys.End: return "End";
                case Keys.PageUp: return "Page Up";
                case Keys.PageDown: return "Page Down";
                case Keys.Up: return "↑ Up";
                case Keys.Down: return "↓ Down";
                case Keys.Left: return "← Left";
                case Keys.Right: return "→ Right";
                case Keys.CapsLock: return "Caps Lock";
                case Keys.NumLock: return "Num Lock";
                case Keys.Scroll: return "Scroll Lock";
                case Keys.PrintScreen: return "Print Screen";
                case Keys.Pause: return "Pause";
                
                // Modifiers (EN/FR: Modificateurs)
                case Keys.LShiftKey:
                case Keys.ShiftKey: return "Shift";
                case Keys.RShiftKey: return "Right Shift";
                case Keys.LControlKey:
                case Keys.ControlKey: return "Ctrl";
                case Keys.RControlKey: return "Right Ctrl";
                case Keys.LMenu:
                case Keys.Menu: return "Alt";
                case Keys.RMenu: return "Alt Gr";
                case Keys.LWin: return "Win";
                case Keys.RWin: return "Right Win";
                
                // Numpad (EN/FR: Pavé numérique)
                case Keys.NumPad0: return "Num 0";
                case Keys.NumPad1: return "Num 1";
                case Keys.NumPad2: return "Num 2";
                case Keys.NumPad3: return "Num 3";
                case Keys.NumPad4: return "Num 4";
                case Keys.NumPad5: return "Num 5";
                case Keys.NumPad6: return "Num 6";
                case Keys.NumPad7: return "Num 7";
                case Keys.NumPad8: return "Num 8";
                case Keys.NumPad9: return "Num 9";
                case Keys.Multiply: return "Num *";
                case Keys.Add: return "Num +";
                case Keys.Subtract: return "Num -";
                case Keys.Divide: return "Num /";
                case Keys.Decimal: return "Num .";
                
                // Function keys stay the same (EN/FR: Touches fonction restent identiques)
                default:
                    return pureKey.ToString() + (hasShift ? " (Shift)" : "");
            }
        }

        public override bool Equals(object obj)
        {
            var other = obj as ButtonAction;
            if (other == null)
                return false;

            return Special == other.Special && Key == other.Key;
        }

        public override int GetHashCode()
        {
            return Special.GetHashCode() ^ Key.GetHashCode();
        }
    }


    // LED layout types for different lightgun configurations (EN/FR: Types de configuration LED pour différents lightguns)
    public enum LEDLayoutType
    {
        WiimoteBar = 0,      // Horizontal LED bar (2 LEDs) - Standard Wiimote sensor bar
        Gun4IRDiamond = 1,   // Diamond/Rhombus pattern (4 LEDs) - Gun4IR configuration
        TwoWiimoteBar = 2,   // 2 Wiimote Sensor Bars (Top/Bottom) - Dual sensor bar configuration
        FourCorners = 3,     // 4 LEDs at screen corners - Individual corner LEDs
        // [V59] EN: Experimental PnP 3D tracking for WiimoteBar (2 LEDs) — hybrid:
        //     bilinear base + 3D corrections (distance, roll, IR offset).
        //     FR: Tracking PnP 3D expérimental pour WiimoteBar (2 LEDs) — hybride :
        //     base bilinéaire + corrections 3D (distance, roll, IR offset).
        WiimoteBarPnP = 4
    }

    // Mouse implementation mode (EN/FR: Mode d'implémentation souris)
    public enum MouseMode
    {
        SendInput = 0,   // Legacy single-player mode using SendInput (EN/FR: Mode legacy mono-joueur utilisant SendInput)
        RawInput = 1,    // Multi-player mode using VMulti driver (EN/FR: Mode multi-joueur utilisant pilote VMulti)
        RawInputUmdf = 2 // [V57d] Multi-player mode using the UMDF2/HIDMaestro host - no signed kernel driver, no test mode (EN/FR: Mode multi-joueur via l'hôte UMDF2/HIDMaestro - pas de pilote kernel signé, pas de test mode)
    }

    // Auto-start options (EN/FR: Options de démarrage automatique)
    public enum AutoStartMode
    {
        None = 0,
        Windows = 1,
        RetroBat = 2
    }

    public class WiimoteCalibration
    {
        public string UniqueId { get; set; }
        public float PitchOffset { get; set; }
        public float RollOffset { get; set; }
        public float YawOffset { get; set; }
        public float AccXOffset { get; set; }
        public float AccYOffset { get; set; }
        public float AccZOffset { get; set; }
        public float NunAccXOffset { get; set; }
        public float NunAccYOffset { get; set; }
        public float NunAccZOffset { get; set; }
        public float NunStickXOffset { get; set; }
        public float NunStickYOffset { get; set; }
    }

    /// <summary>
    /// EN: [V61-FIX-6] One AUTO off-screen reload FOREGROUND exclusion entry.
    ///     The auto reload never fires while an ENABLED entry is the foreground process.
    /// FR: [V61-FIX-6] Une entrée d'exclusion du rechargement AUTO hors écran
    ///     (exécutable au PREMIER PLAN). La recharge auto ne se déclenche jamais
    ///     quand une entrée ACTIVÉE est le processus au premier plan.
    /// </summary>
    public class OffScreenExeExclude
    {
        public string ExeName { get; set; }

        public bool Enabled { get; set; }

        public OffScreenExeExclude() { Enabled = true; }

        public OffScreenExeExclude(string exeName) { ExeName = exeName; Enabled = true; }
    }

    public class Options
    {
        private Options(bool assignDefaults)
        {
            if (assignDefaults)
            {
                MonitorId = 0;
                FirstRun = true; // Default to true so Setup Wizard shows up
                CalibrationTop = -1;
                CalibrationLeft = -1;
                CalibrationCenterX = -1;
                CalibrationCenterY = -1;
                IRSensitivity = 5;
                DetectDolphinbar = true;
                DetectBlueTooth = true;
                ShowNotifications = true;

                WiiA = new ButtonAction(SpecialAction.RightMouse);
                WiiB = new ButtonAction(SpecialAction.LeftMouse);
                WiiUp = new ButtonAction(Keys.Up);
                WiiDown = new ButtonAction(Keys.Down);
                WiiLeft = new ButtonAction(Keys.Left);
                WiiRight = new ButtonAction(Keys.Right);
                WiiOne = new ButtonAction(SpecialAction.MiddleMouse);
                WiiTwo = new ButtonAction(Keys.Z);
                WiiPlus = new ButtonAction(Keys.Return);
                WiiMinus = new ButtonAction(Keys.ControlKey);
                NunC = new ButtonAction(SpecialAction.RightMouse);
                NunZ = new ButtonAction(SpecialAction.LeftMouse);
                NunUp = new ButtonAction(Keys.Up);
                NunDown = new ButtonAction(Keys.Down);
                NunLeft = new ButtonAction(Keys.Left);
                NunRight = new ButtonAction(Keys.Right);

                PreferredMacP1 = "";
                PreferredMacP2 = "";
                PreferredMacP3 = "";
                PreferredMacP4 = "";

                Enable4Players = true;
                FirstRun = true;
                ShowSetupWizard = true;
                UseSharedKeyboard = true;
                
                // Keyboard debugging defaults (EN/FR: Valeurs par défaut pour le débogage clavier)
                ForceKeyboardDeviceIdP1 = 0;
                ForceKeyboardDeviceIdP2 = 0;
                ForceKeyboardDeviceIdP3 = 0;
                ForceKeyboardDeviceIdP4 = 0;
                KeyboardDebugMode = false;

                // Emulator restart options (EN/FR: Options redémarrage émulateur)
                RestartOnDolphin = true;
                RestartOnCemu = true;

                // Initialize player mappings (EN/FR: Initialiser les mappings par joueur)
                P1Mappings = PlayerMappings.CreateDefault(1);
                P2Mappings = PlayerMappings.CreateDefault(2);
                P3Mappings = PlayerMappings.CreateDefault(3);
                P4Mappings = PlayerMappings.CreateDefault(4);
                
                // Gesture defaults (EN/FR: Valeurs par défaut pour les gestes)
                EnableOffScreenReload = false;
                OffScreenReloadAuto = false;
                OffScreenAutoReloadAction = new ButtonAction(SpecialAction.RightMouse);
                EnableDevGestures = false; // Hidden: Must be manually enabled in XML (EN/FR: Caché : Doit être activé manuellement)
                EnableShakeReload = false;
                ShakeSensitivity = 2; // 0=Very Low, 1=Low, 2=Medium, 3=High (EN/FR: 2=Moyen)
                ShakeFromNunchuk = false; // false=Wiimote, true=Nunchuk

                // [V55y] Reload rumble defaults (EN/FR: Valeurs par défaut vibration rechargement)
                ReloadRumbleEnabled = true;   // ON by default (EN/FR: Activée par défaut)
                ReloadRumbleIntensity = 60;   // 0-100
                ReloadRumbleStyle = 0;        // 0=Ratchet, 1=Short, 2=Long, 3=Custom
                ReloadRumbleTriggerAction = new ButtonAction(SpecialAction.RightMouse);

                // [V55z] Custom style defaults (EN/FR: Valeurs par défaut du style personnalisé)
                ReloadRumbleCustomTicks = 4;      // 1-10 tics
                ReloadRumbleCustomOnMs = 60;      // 10-500ms per tic ON
                ReloadRumbleCustomOffMs = 90;     // 10-500ms per tic OFF
                EnableGrenadeGesture = false;
                GrenadeFromNunchuk = false;

                // [V61-FIX-9] EN: OffScreenAutoExcludes is DELIBERATELY NOT initialized
                //     here. XmlSerializer APPENDS deserialized items to a pre-initialized
                //     List<T> instead of replacing it — initializing the defaults in the
                //     constructor re-added emulationstation.exe + explorer.exe on EVERY
                //     load (duplicates accumulated at each restart, found in the user's
                //     settings.cfg). The defaults are applied POST-LOAD by
                //     NormalizeOffScreenAutoExcludes() when the property is null (fresh
                //     install or config without the element).
                //     FR: OffScreenAutoExcludes n'est VOLONTAIREMENT PAS initialisé ici.
                //     XmlSerializer AJOUTE les éléments désérialisés à une List<T>
                //     pré-initialisée au lieu de la remplacer — initialiser les défauts
                //     dans le constructeur ré-ajoutait emulationstation.exe +
                //     explorer.exe à CHAQUE chargement (doublons accumulés à chaque
                //     restart, constatés dans le settings.cfg user). Les défauts sont
                //     appliqués POST-CHARGEMENT par NormalizeOffScreenAutoExcludes()
                //     quand la propriété est null (install neuve ou config sans l'élément).

                PermissiveWiimoteBarCalibration = false;

                // [V59-FIX-4e] EN: ScreenDiagonalInches default line removed with the property
                //     (user decision). FR: Ligne de défaut ScreenDiagonalInches retirée
                //     avec la propriété (décision user).

                UseDynamicPerspective_P1 = false;
                UseDynamicPerspective_P2 = false;
                UseDynamicPerspective_P3 = false;
                UseDynamicPerspective_P4 = false;

                DynamicPerspectiveOffsetY_P1 = 0;
                DynamicPerspectiveOffsetY_P2 = 0;
                DynamicPerspectiveOffsetY_P3 = 0;
                DynamicPerspectiveOffsetY_P4 = 0;

                DynamicPerspectiveOffsetX_P1 = 0;
                DynamicPerspectiveOffsetX_P2 = 0;
                DynamicPerspectiveOffsetX_P3 = 0;
                DynamicPerspectiveOffsetX_P4 = 0;

                EnableWeaponRumble_P1 = true;
                EnableWeaponRumble_P2 = true;
                EnableWeaponRumble_P3 = true;
                EnableWeaponRumble_P4 = true;

                AllowContinuousRumble_P1 = true;
                AllowContinuousRumble_P2 = true;
                AllowContinuousRumble_P3 = true;
                AllowContinuousRumble_P4 = true;

                RumbleIntensity_P1 = 50;
                RumbleIntensity_P2 = 50;
                RumbleIntensity_P3 = 50;
                RumbleIntensity_P4 = 50;

                RumbleDurationMs_P1 = 60;
                RumbleDurationMs_P2 = 60;
                RumbleDurationMs_P3 = 60;
                RumbleDurationMs_P4 = 60;

                RumbleRepetitionMs_P1 = 150;
                RumbleRepetitionMs_P2 = 150;
                RumbleRepetitionMs_P3 = 150;
                RumbleRepetitionMs_P4 = 150;

                // Locked player slots (EN/FR: Slots joueur verrouillés)
                LockedSlot_P1 = false;
                LockedSlot_P2 = false;
                LockedSlot_P3 = false;
                LockedSlot_P4 = false;

                // IR Tracking Optimizations (EN/FR: Optimisations tracking IR)
                EnableIRSmoothing = false;
                IRSmoothingStrength = 1;
                IRSmoothingStrengthV2 = 1;
                EnableHomographyCache = false;
                UseIRExtrapolation = false;
                IRExtrapolationStrength = 0.5f;
                IRExtrapolationStrengthV2 = 0.3f;
                EnableDistanceCompensation = false;

                EnableVirtualPolling = false;
                VirtualPollingRate = 500;
                VirtualPollingRateV2 = 500;

                DefaultMouseMode = MouseMode.RawInput;
                UiScalePercent = 100; // [V57n]

                AutoLockVMultiDevices = true;
                PersistentGamePads = false;
                EnableGamePadSwapMode = false;

                P1GamePadMappings = new GamePadMappings();
                P2GamePadMappings = new GamePadMappings();
                P3GamePadMappings = new GamePadMappings();
                P4GamePadMappings = new GamePadMappings();

                LoggingLevel = LogLevel.INFO;

                // [V59-FIX-12] EN: ACTUAL runtime defaults for the declared-geometry
                //     fields — [DefaultValue] attributes are metadata only (the
                //     properties compiled to 0f, which the UI clamped to the minimum:
                //     the user saw "20 mm / 20°"). Wii sensor bar LED spacing = 200mm
                //     (Wii/Blamcon spec tables); default FOV = 45° (the classic figure
                //     for the PixArt IR camera — EDITABLE: the field exists precisely
                //     because the FOV varies by source/lens; 33° horizontal is also
                //     cited. Verify empirically: tape-measure your real distance and
                //     adjust FOV until the [dist] display matches).
                //     FR: Défauts RUNTIME réels des champs de géométrie déclarée — les
                //     attributs [DefaultValue] sont des métadonnées seulement (les
                //     propriétés compilaient à 0f, clampées au minimum par l'UI :
                //     l'user voyait « 20 mm / 20° »). Écartement LEDs barre Wii = 200 mm
                //     (tables de spec Wii/Blamcon) ; FOV défaut = 45° (figure classique
                //     de la caméra IR PixArt — MODIFIABLE : le champ existe justement
                //     parce que le FOV varie selon la source/lentille ; 33° horizontal
                //     est aussi cité. Vérification empirique : mesurez votre distance
                //     réelle au mètre ruban et ajustez le FOV jusqu'à ce que l'affiche
                //     [dist] corresponde).
                PnpLedSpacingMM = 200f;
                // [V59-FIX-12b] EN: Default FOV = 33° horizontal — per the Johnny Chung
                //     Lee article on the PixArt camera (128x96 sensor, ~33°/23° native).
                //     With a 180° fisheye: enter the EFFECTIVE horizontal FOV (~130-140°,
                //     the lens compresses 180° onto the native sensor — NOT 180).
                //     FR: FOV défaut = 33° horizontal — selon l'article Johnny Chung
                //     Lee sur la caméra PixArt (capteur 128x96, ~33°/23° natif).
                //     Avec un fisheye 180° : saisir le FOV horizontal EFFECTIF
                //     (~130-140°, la lentille compresse 180° sur le capteur natif —
                //     PAS 180).
                PnpLensFovDeg = 38f; // [V59-FIX-28] Default 38 deg (measured Wiimote sensor baseline)

                // Standalone Mode defaults (EN/FR: Valeurs par défaut du mode Standalone)
                StandaloneMode = false;
                PCSX2Path = "";
                DuckStationPath = "";
                DolphinPath = "";
                CemuPath = "";
                EnableFPSMode = false;
                AutoStart = AutoStartMode.None;

                // [V42/V55o] EmulationStation integration defaults (EN/FR: Valeurs par défaut intégration ES)
                EsScriptsEnabled = true;    // Install/verify ES scripts (game-start / system-selected)
                EsTileHotkeyEnabled = true; // Long-press PLUS opens the profile tile modal
                EsTileHotkeyDelayMs = 3000; // [V55o] 3s default (reduced from 4s)
                LockModeOnGameStart = true; // [V55o] Lock active mode on ES game launch (default ON)

                // Motion Plus/Accelerometer disable for problematic Wiimote models (EN/FR: Désactivation MP/Accel pour modèles problématiques)
                DisableMotionPlusAndAccelerometer = true; // Default to True to disable MP/accelerometer (EN/FR: True par défaut pour désactiver MP/accel)

                // EN: One-time migration flag: null/empty = not yet migrated, "2.3.5.26" = already migrated
                // FR: Flag de migration unique : null/vide = pas encore migré, "2.3.5.26" = déjà migré
                MpDisableMigratedVersion = null;

                DisableDolphinBarHidBlocklist = true;
            }
        }

        private Options() : this(true)
        {
        }
        
        public float GyroDeadzone;

        public System.Collections.Generic.List<WiimoteCalibration> SavedCalibrations = new System.Collections.Generic.List<WiimoteCalibration>();

        private static Options _instance;
        private static readonly object _saveLock = new object();

        public static Options Load()
        {
            string path = GetSettingsFilename();

            if (File.Exists(path))
            {
                try
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(Options));
                    // Read file to memory to allow checking content and saving if needed without lock
                    // (EN/FR: Lire en mémoire pour vérifier contenu et sauver si besoin sans verrou)
                    byte[] fileData = File.ReadAllBytes(path);
                    string fileContent = System.Text.Encoding.UTF8.GetString(fileData);
                    bool needsPurge = fileContent.Contains("<EnableGyroAiming>");
                    // EN: needsMpDisableUpdate kept for backward compat (XML tag missing = very old config)
                    // FR: needsMpDisableUpdate conservé pour rétrocompatibilité (tag XML absent = config très ancienne)
                    bool needsMpDisableUpdate = !fileContent.Contains("<DisableMotionPlusAndAccelerometer>");
                    // EN: needsMpV2326Migration = true if config does NOT yet contain the v2.3.5.26 migration flag
                    // FR: needsMpV2326Migration = true si le config ne contient pas encore le flag de migration v2.3.5.26
                    bool needsMpV2326Migration = !fileContent.Contains("<MpDisableMigratedToV2326>");

                    using (MemoryStream stream = new MemoryStream(fileData))
                    {
                        var options = serializer.Deserialize(stream) as Options;

                        // [V59-FIX-11] EN: Migration — the PNP-Hybrid dropdown entry was
                        //     removed; a persisted WiimoteBarPnP selection becomes
                        //     Wiimote Bar + the hybrid checkbox ON.
                        //     FR: Migration — l'entrée PNP-Hybrid du dropdown a été
                        //     retirée ; une sélection WiimoteBarPnP persistée devient
                        //     Wiimote Bar + la case hybride ON.
                        if (options.LEDLayout == LEDLayoutType.WiimoteBarPnP)
                        {
                            options.LEDLayout = LEDLayoutType.WiimoteBar;
                            options.WiimoteBarHybridPnp = true;
                        }

                        // Apply log level immediately (EN/FR: Appliquer niveau de log immédiatement)
                        SimpleLogger.Instance.Threshold = options.LoggingLevel;
                        SimpleLogger.Instance.Info(string.Format("[Options] Loaded settings from: {0}", path));

                        if (options.HotkeyProfileP1 != null)
                        {
                             SimpleLogger.Instance.Info(string.Format("[Options] Loaded P1 Hotkeys: {0}", options.HotkeyProfileP1.Hotkeys.Count));
                             foreach(var hk in options.HotkeyProfileP1.Hotkeys)
                             {
                                 SimpleLogger.Instance.Info(string.Format("[Options] P1 Hotkey: {0}", hk.GetDisplayName()));
                             }
                        }
                        else
                        {
                             SimpleLogger.Instance.Info("[Options] Loaded P1 Hotkeys: NULL");
                        }

                        // Migrate legacy calibration to per-player if needed (EN/FR: Migrer calibration héritée vers par-joueur si besoin)
                        if (options.CalibrationTop != -1 && options.CalibrationTopP1 == -1)
                        {
                            // Copy legacy calibration to all players (6-parameter format)
                            // (EN/FR: Copier calibration héritée vers tous les joueurs - format 6 paramètres)
                            for (int i = 1; i <= 4; i++)
                            {
                                options.SetCalibrationForPlayer(i, 
                                    options.CalibrationLeft,     // topLeftX
                                    options.CalibrationTop,      // topLeftY
                                    -1, -1, -1, -1, -1, -1);    // TR, BR, BL = -1 (non calibré)
                            }
                            SimpleLogger.Instance.Info("Migrated legacy calibration to per-player calibration");
                            options.Save(); // Save migration
                        }



                        if (needsPurge)
                        {
                            options.Save();
                            SimpleLogger.Instance.Info("[Options] Auto-purged deprecated <EnableGyroAiming> settings from config.");
                        }

                        // EN: Auto-add DisableMotionPlusAndAccelerometer for very old configs (XML tag missing)
                        // FR: Auto-ajouter DisableMotionPlusAndAccelerometer pour les très anciens configs (tag XML absent)
                        if (needsMpDisableUpdate)
                        {
                            options.DisableMotionPlusAndAccelerometer = false;
                            options.MpDisableMigratedVersion = "2.3.5.26"; // EN: Mark as migrated / FR: Marquer comme migré
                            options.MpDisableMigratedToV2326 = true; // EN: Legacy compat / FR: Compat legacy
                            options.Save();
                            SimpleLogger.Instance.Info("[Options] Auto-added DisableMotionPlusAndAccelerometer setting (default=False) + migration stamp to config.");
                        }
                        // EN: One-time migration for v2.3.5.26: runs if MpDisableMigratedVersion is not "2.3.5.26".
                        // Detects old configs regardless of what MpDisableMigratedToV2326 (bool) contained.
                        // Forces DisableMotionPlusAndAccelerometer = false ONCE, then stamps version so it never runs again.
                        // FR: Migration unique pour v2.3.5.26 : s’exécute si MpDisableMigratedVersion n’est pas "2.3.5.26".
                        // Détecte les anciens configs quelle que soit la valeur de MpDisableMigratedToV2326 (bool).
                        // Force DisableMotionPlusAndAccelerometer = false UNE FOIS, puis tampon de version pour ne jamais répéter.
                        else if (options.MpDisableMigratedVersion != "2.3.5.26")
                        {
                            bool wasPreviouslyDisabled = options.DisableMotionPlusAndAccelerometer;
                            options.DisableMotionPlusAndAccelerometer = false; // EN: Force enable MotionPlus / FR: Forcer l'activation du MotionPlus
                            options.MpDisableMigratedVersion = "2.3.5.26"; // EN: Stamp version / FR: Tamponner la version
                            options.MpDisableMigratedToV2326 = true; // EN: Legacy compat / FR: Compat legacy
                            options.Save();
                            SimpleLogger.Instance.Info(string.Format(
                                "[Options] v2.3.5.26 migration: DisableMotionPlusAndAccelerometer was {0}, reset to False. Version stamp set. User can re-enable manually from now on.",
                                wasPreviouslyDisabled));
                        }

                        // EN: [V55o] Auto-upgrade ES Scripts options to default ON (true) & set long-press PLUS delay to 3s (3000ms).
                        // FR: [V55o] Mise à niveau auto des options ES Scripts par défaut à ON (true) et délai appui long PLUS à 3s (3000ms).
                        bool needsEsUpgrade = false;
                        if (!fileContent.Contains("<LockModeOnGameStart>"))
                        {
                            options.LockModeOnGameStart = true;
                            needsEsUpgrade = true;
                        }
                        if (!fileContent.Contains("<EsScriptsEnabled>"))
                        {
                            options.EsScriptsEnabled = true;
                            needsEsUpgrade = true;
                        }
                        if (!fileContent.Contains("<EsTileHotkeyEnabled>"))
                        {
                            options.EsTileHotkeyEnabled = true;
                            needsEsUpgrade = true;
                        }
                        if (!fileContent.Contains("<EsTileHotkeyDelayMs>") || options.EsTileHotkeyDelayMs == 4000)
                        {
                            options.EsTileHotkeyDelayMs = 3000;
                            needsEsUpgrade = true;
                        }

                        if (needsEsUpgrade)
                        {
                            options.Save();
                            SimpleLogger.Instance.Info("[Options] [V55o] Auto-upgraded ES Scripts settings: all 3 options ON, long-press PLUS delay set to 3s.");
                        }

                        // [V61-FIX-9] EN/FR: normalize the AUTO off-screen reload
                        //     exclusions (defaults when absent, dedupe the duplicates
                        //     accumulated by the pre-3.1.6.1 XmlSerializer append bug).
                        NormalizeOffScreenAutoExcludes(options);

                        if (options.OffScreenAutoReloadAction == null)
                            options.OffScreenAutoReloadAction = new ButtonAction(SpecialAction.RightMouse);
                        if (options.ReloadRumbleTriggerAction == null)
                            options.ReloadRumbleTriggerAction = new ButtonAction(SpecialAction.RightMouse);

                        return options;
                    }
                }
                catch (Exception ex)
                {
                    SimpleLogger.Instance.Error("Failed to load settings: " + ex.ToString());
                }
            }

            Options fresh = new Options(true);
            NormalizeOffScreenAutoExcludes(fresh); // [V61-FIX-9] defaults on fresh install / error
            return fresh;
        }

        /// <summary>
        /// EN: [V61-FIX-9] Normalizes the AUTO off-screen reload exclusions AFTER loading:
        ///     - null (fresh install, or config predating the feature) -> factory defaults:
        ///       emulationstation.exe (RetroBat frontend) + explorer.exe (Windows shell);
        ///     - otherwise DEDUPE (case-insensitive by ExeName, first occurrence kept):
        ///       XmlSerializer APPENDS deserialized items to a pre-initialized List<T>
        ///       instead of replacing it — initializing the list in the constructor
        ///       re-added the two defaults on EVERY load, accumulating duplicates at
        ///       each restart (found in the user's settings.cfg: 8 entries = 4x the 2
        ///       defaults). The cleanup is saved and logged once.
        /// FR: [V61-FIX-9] Normalise les exclusions du rechargement AUTO hors écran
        ///     APRÈS chargement :
        ///     - null (install neuve, ou config antérieure à la fonction) -> défauts
        ///       d'usine : emulationstation.exe (frontend RetroBat) + explorer.exe
        ///       (shell Windows) ;
        ///     - sinon DÉDOUBLONNAGE (insensible à la casse par ExeName, première
        ///       occurrence conservée) : XmlSerializer AJOUTE les éléments désérialisés
        ///       à une List<T> pré-initialisée au lieu de la remplacer — initialiser
        ///       la liste dans le constructeur ré-ajoutait les deux défauts à CHAQUE
        ///       chargement, accumulant des doublons à chaque restart (constaté dans le
        ///       settings.cfg user : 8 entrées = 4x les 2 défauts). Le nettoyage est
        ///       sauvegardé et loggé une fois.
        /// </summary>
        private static void NormalizeOffScreenAutoExcludes(Options options)
        {
            if (options == null) return;

            if (options.OffScreenAutoExcludes == null)
            {
                options.OffScreenAutoExcludes = new System.Collections.Generic.List<OffScreenExeExclude>
                {
                    new OffScreenExeExclude("emulationstation.exe"),
                    new OffScreenExeExclude("explorer.exe")
                };
                SimpleLogger.Instance.Info("[V61-FIX-6] Auto off-screen reload exclusions: defaults applied (emulationstation.exe, explorer.exe).");
                return;
            }

            // EN/FR: dedupe - keep the FIRST occurrence of each executable (the
            //     duplicates are identical factory defaults), drop empty entries.
            var seen = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var deduped = new System.Collections.Generic.List<OffScreenExeExclude>();
            int removed = 0;
            foreach (OffScreenExeExclude entry in options.OffScreenAutoExcludes)
            {
                if (entry == null || string.IsNullOrEmpty(entry.ExeName) || string.IsNullOrWhiteSpace(entry.ExeName))
                {
                    removed++;
                    continue;
                }
                if (seen.Add(entry.ExeName.Trim())) deduped.Add(entry);
                else removed++;
            }

            if (removed > 0)
            {
                options.OffScreenAutoExcludes = deduped;
                options.Save();
                SimpleLogger.Instance.Info("[V61-FIX-9] Auto off-screen reload exclusions: " + removed +
                    " duplicate/empty entr" + (removed > 1 ? "ies" : "y") +
                    " removed (XmlSerializer append bug fixed - defaults were re-added at every restart).");
            }
        }

        // Get calibration for specific player - 4-POINT FORMAT (EN/FR: Obtenir calibration pour joueur spécifique - FORMAT 4-POINTS)
        // Returns: float[8] = (TL.X, TL.Y, TR.X, TR.Y, BR.X, BR.Y, BL.X, BL.Y)
        // AUTO-MIGRATES from old 3-point format (no BL) or 2-point format (centerX/centerY)
        // (EN/FR: MIGRATION AUTO depuis ancien format 3-points ou 2-points)
        public float[] GetCalibrationForPlayer(int playerIndex)
        {
            // Get stored values based on player (EN/FR: Obtenir valeurs stockées selon joueur)
            float topLeftY, topLeftX, centerX, centerY, topRightX, topRightY, bottomRightX, bottomRightY, bottomLeftX, bottomLeftY;
            
            switch (playerIndex)
            {
                case 1:
                    topLeftY = CalibrationTopP1;
                    topLeftX = CalibrationLeftP1;
                    centerX = CalibrationCenterXP1;
                    centerY = CalibrationCenterYP1;
                    topRightX = CalibrationTopRightXP1;
                    topRightY = CalibrationTopRightYP1;
                    bottomRightX = CalibrationBottomRightXP1;
                    bottomRightY = CalibrationBottomRightYP1;
                    bottomLeftX = CalibrationBottomLeftXP1;
                    bottomLeftY = CalibrationBottomLeftYP1;
                    break;
                case 2:
                    topLeftY = CalibrationTopP2;
                    topLeftX = CalibrationLeftP2;
                    centerX = CalibrationCenterXP2;
                    centerY = CalibrationCenterYP2;
                    topRightX = CalibrationTopRightXP2;
                    topRightY = CalibrationTopRightYP2;
                    bottomRightX = CalibrationBottomRightXP2;
                    bottomRightY = CalibrationBottomRightYP2;
                    bottomLeftX = CalibrationBottomLeftXP2;
                    bottomLeftY = CalibrationBottomLeftYP2;
                    break;
                case 3:
                    topLeftY = CalibrationTopP3;
                    topLeftX = CalibrationLeftP3;
                    centerX = CalibrationCenterXP3;
                    centerY = CalibrationCenterYP3;
                    topRightX = CalibrationTopRightXP3;
                    topRightY = CalibrationTopRightYP3;
                    bottomRightX = CalibrationBottomRightXP3;
                    bottomRightY = CalibrationBottomRightYP3;
                    bottomLeftX = CalibrationBottomLeftXP3;
                    bottomLeftY = CalibrationBottomLeftYP3;
                    break;
                case 4:
                    topLeftY = CalibrationTopP4;
                    topLeftX = CalibrationLeftP4;
                    centerX = CalibrationCenterXP4;
                    centerY = CalibrationCenterYP4;
                    topRightX = CalibrationTopRightXP4;
                    topRightY = CalibrationTopRightYP4;
                    bottomRightX = CalibrationBottomRightXP4;
                    bottomRightY = CalibrationBottomRightYP4;
                    bottomLeftX = CalibrationBottomLeftXP4;
                    bottomLeftY = CalibrationBottomLeftYP4;
                    break;
                default:
                    return new float[] { -1, -1, - 1, -1, -1, -1, -1, -1 };
            }

            // AUTO-MIGRATION 1: 2-point → 3-point (centerX/centerY → topRight/bottomRight)
            // (EN/FR: MIGRATION AUTO 1: 2-points → 3-points)
            if (topRightX == -1 && centerX != -1 && centerY != -1 && topLeftX != -1 && topLeftY != -1)
            {
                float deltaX = centerX - topLeftX;
                float deltaY = centerY - topLeftY;
                topRightX = centerX + deltaX;
                topRightY = topLeftY;
                bottomRightX = centerX + deltaX;
                bottomRightY = centerY + deltaY;
                SimpleLogger.Instance.Info(string.Format("Migrated Player {0} from old 2-point to 3-point calibration format", playerIndex));
            }

            // AUTO-MIGRATION 2: 3-point → 4-point (extrapolate bottomLeft)
            // (EN/FR: MIGRATION AUTO 2: 3-points → 4-points - extrapoler bottomLeft)
            if (bottomLeftX == -1 && topLeftX != -1 && bottomRightY != -1)
            {
                // Extrapolate BL from TL (same X) and BR (same Y)
                bottomLeftX = topLeftX;
                bottomLeftY = bottomRightY;
                SimpleLogger.Instance.Info(string.Format("Migrated Player {0} from 3-point to 4-point calibration (extrapolated BL)", playerIndex));
            }

            // Return 8 values: TL.X, TL.Y, TR.X, TR.Y, BR.X, BR.Y, BL.X, BL.Y
            return new float[] { topLeftX, topLeftY, topRightX, topRightY, bottomRightX, bottomRightY, bottomLeftX, bottomLeftY };
        }

        // Set calibration for specific player - 4-POINT FORMAT (EN/FR: Définir calibration pour joueur spécifique - FORMAT 4-POINTS)
        // Parameters: TL.X, TL.Y, TR.X, TR.Y, BR.X, BR.Y, BL.X, BL.Y
        public void SetCalibrationForPlayer(int playerIndex, float topLeftX, float topLeftY, float topRightX, float topRightY, float bottomRightX, float bottomRightY, float bottomLeftX, float bottomLeftY)
        {
            switch (playerIndex)
            {
                case 1:
                    CalibrationLeftP1 = topLeftX;
                    CalibrationTopP1 = topLeftY;
                    CalibrationTopRightXP1 = topRightX;
                    CalibrationTopRightYP1 = topRightY;
                    CalibrationBottomRightXP1 = bottomRightX;
                    CalibrationBottomRightYP1 = bottomRightY;
                    CalibrationBottomLeftXP1 = bottomLeftX;
                    CalibrationBottomLeftYP1 = bottomLeftY;
                    break;
                case 2:
                    CalibrationLeftP2 = topLeftX;
                    CalibrationTopP2 = topLeftY;
                    CalibrationTopRightXP2 = topRightX;
                    CalibrationTopRightYP2 = topRightY;
                    CalibrationBottomRightXP2 = bottomRightX;
                    CalibrationBottomRightYP2 = bottomRightY;
                    CalibrationBottomLeftXP2 = bottomLeftX;
                    CalibrationBottomLeftYP2 = bottomLeftY;
                    break;
                case 3:
                    CalibrationLeftP3 = topLeftX;
                    CalibrationTopP3 = topLeftY;
                    CalibrationTopRightXP3 = topRightX;
                    CalibrationTopRightYP3 = topRightY;
                    CalibrationBottomRightXP3 = bottomRightX;
                    CalibrationBottomRightYP3 = bottomRightY;
                    CalibrationBottomLeftXP3 = bottomLeftX;
                    CalibrationBottomLeftYP3 = bottomLeftY;
                    break;
                case 4:
                    CalibrationLeftP4 = topLeftX;
                    CalibrationTopP4 = topLeftY;
                    CalibrationTopRightXP4 = topRightX;
                    CalibrationTopRightYP4 = topRightY;
                    CalibrationBottomRightXP4 = bottomRightX;
                    CalibrationBottomRightYP4 = bottomRightY;
                    CalibrationBottomLeftXP4 = bottomLeftX;
                    CalibrationBottomLeftYP4 = bottomLeftY;
                    break;
            }
            Save();
        }
        public static Options Instance
        {
            get
            {
                if (_instance == null)
                {
                    // Use the robust Load() method instead of direct deserialization
                    // (EN/FR: Utiliser la méthode Load() robuste au lieu de désérialisation directe)
                    _instance = Load();

                    // Migrate old mappings to P1 if PlayerMappings are null (EN/FR: Migrer anciens mappings vers P1)
                    if (_instance.P1Mappings == null)
                    {
                        _instance.P1Mappings = new PlayerMappings(); // Has defaults already
                        
                        // Only copy old mappings if they are valid (not None/None)
                        if (_instance.WiiA != null && (_instance.WiiA.Special != SpecialAction.None || _instance.WiiA.Key != Keys.None)) 
                            _instance.P1Mappings.WiiA = _instance.WiiA;
                        if (_instance.WiiB != null && (_instance.WiiB.Special != SpecialAction.None || _instance.WiiB.Key != Keys.None)) 
                            _instance.P1Mappings.WiiB = _instance.WiiB;
                        if (_instance.WiiUp != null && (_instance.WiiUp.Special != SpecialAction.None || _instance.WiiUp.Key != Keys.None)) 
                            _instance.P1Mappings.WiiUp = _instance.WiiUp;
                        if (_instance.WiiDown != null && (_instance.WiiDown.Special != SpecialAction.None || _instance.WiiDown.Key != Keys.None)) 
                            _instance.P1Mappings.WiiDown = _instance.WiiDown;
                        if (_instance.WiiLeft != null && (_instance.WiiLeft.Special != SpecialAction.None || _instance.WiiLeft.Key != Keys.None)) 
                            _instance.P1Mappings.WiiLeft = _instance.WiiLeft;
                        if (_instance.WiiRight != null && (_instance.WiiRight.Special != SpecialAction.None || _instance.WiiRight.Key != Keys.None)) 
                            _instance.P1Mappings.WiiRight = _instance.WiiRight;
                        if (_instance.WiiOne != null && (_instance.WiiOne.Special != SpecialAction.None || _instance.WiiOne.Key != Keys.None)) 
                            _instance.P1Mappings.WiiOne = _instance.WiiOne;
                        if (_instance.WiiTwo != null && (_instance.WiiTwo.Special != SpecialAction.None || _instance.WiiTwo.Key != Keys.None)) 
                            _instance.P1Mappings.WiiTwo = _instance.WiiTwo;
                        if (_instance.WiiPlus != null && (_instance.WiiPlus.Special != SpecialAction.None || _instance.WiiPlus.Key != Keys.None)) 
                            _instance.P1Mappings.WiiPlus = _instance.WiiPlus;
                        if (_instance.WiiMinus != null && (_instance.WiiMinus.Special != SpecialAction.None || _instance.WiiMinus.Key != Keys.None)) 
                            _instance.P1Mappings.WiiMinus = _instance.WiiMinus;
                        if (_instance.NunC != null && (_instance.NunC.Special != SpecialAction.None || _instance.NunC.Key != Keys.None)) 
                            _instance.P1Mappings.NunC = _instance.NunC;
                        if (_instance.NunZ != null && (_instance.NunZ.Special != SpecialAction.None || _instance.NunZ.Key != Keys.None)) 
                            _instance.P1Mappings.NunZ = _instance.NunZ;
                        if (_instance.NunUp != null && (_instance.NunUp.Special != SpecialAction.None || _instance.NunUp.Key != Keys.None)) 
                            _instance.P1Mappings.NunUp = _instance.NunUp;
                        if (_instance.NunDown != null && (_instance.NunDown.Special != SpecialAction.None || _instance.NunDown.Key != Keys.None)) 
                            _instance.P1Mappings.NunDown = _instance.NunDown;
                        if (_instance.NunLeft != null && (_instance.NunLeft.Special != SpecialAction.None || _instance.NunLeft.Key != Keys.None)) 
                            _instance.P1Mappings.NunLeft = _instance.NunLeft;
                        if (_instance.NunRight != null && (_instance.NunRight.Special != SpecialAction.None || _instance.NunRight.Key != Keys.None)) 
                            _instance.P1Mappings.NunRight = _instance.NunRight;
                    }
                    if (_instance.P2Mappings == null) _instance.P2Mappings = new PlayerMappings();
                    if (_instance.P3Mappings == null) _instance.P3Mappings = new PlayerMappings();
                    if (_instance.P4Mappings == null) _instance.P4Mappings = new PlayerMappings();

                    // Initialize GamePad mappings if missing (e.g. update from old version)
                    // (EN/FR: Initialiser mappings GamePad si manquants)
                    if (_instance.P1GamePadMappings == null) _instance.P1GamePadMappings = new GamePadMappings();
                    if (_instance.P2GamePadMappings == null) _instance.P2GamePadMappings = new GamePadMappings();
                    if (_instance.P3GamePadMappings == null) _instance.P3GamePadMappings = new GamePadMappings();
                    if (_instance.P4GamePadMappings == null) _instance.P4GamePadMappings = new GamePadMappings();

                    // Apply log level immediately (EN/FR: Appliquer niveau de log immédiatement)
                    SimpleLogger.Instance.Threshold = _instance.LoggingLevel;
                }

                HidTransportSettings.Refresh(_instance);
                return _instance;
            }
        }

        public void Save()
        {
            lock (_saveLock)
            {
                try
                {
                    string xml = this.ToXml();
                    string filename = GetSettingsFilename();
                    WriteTextAtomically(filename, xml);
                    HidTransportSettings.Refresh(this);

                    SimpleLogger.Instance.Info(string.Format("Options saved atomically to: {0} (Size: {1} bytes)", filename, xml.Length));
                    int index = xml.IndexOf("<HotkeyProfileP1>");
                    if (index >= 0)
                    {
                        int end = xml.IndexOf("</HotkeyProfileP1>", index);
                        if (end > index)
                        {
                            string snippet = xml.Substring(index, Math.Min(500, end - index));
                            SimpleLogger.Instance.Info("HotkeyProfileP1 XML Check: " + snippet.Replace("\r", "").Replace("\n", ""));
                        }
                    }
                }
                catch (Exception ex)
                {
                    SimpleLogger.Instance.Error("Failed to save settings atomically: " + ex.ToString());
                }
            }
        }

        internal static void WriteTextAtomically(string filename, string content)
        {
            string temporaryFile = filename + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                for (int attempt = 0; ; attempt++)
                {
                    try
                    {
                        using (var stream = new FileStream(temporaryFile, FileMode.Create, FileAccess.Write, FileShare.None))
                        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                        {
                            writer.Write(content);
                            writer.Flush();
                            stream.Flush(true);
                        }

                        if (File.Exists(filename))
                            File.Replace(temporaryFile, filename, filename + ".bak", true);
                        else
                            File.Move(temporaryFile, filename);
                        break;
                    }
                    catch (IOException) when (attempt < 2)
                    {
                        System.Threading.Thread.Sleep(50);
                    }
                }
            }
            finally
            {
                try { if (File.Exists(temporaryFile)) File.Delete(temporaryFile); } catch { }
            }
        }

        public PlayerMappings GetMappingsForPlayer(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return P1Mappings;
                case 2: return P2Mappings;
                case 3: return P3Mappings;
                case 4: return P4Mappings;
                default: return P1Mappings;
            }
        }


        public void ResetMappings()
        {
            var defaultOptions = new Options(true);
            WiiA = defaultOptions.WiiA;
            WiiB = defaultOptions.WiiB;
            WiiUp = defaultOptions.WiiUp;
            WiiDown = defaultOptions.WiiDown;
            WiiLeft = defaultOptions.WiiLeft;
            WiiRight = defaultOptions.WiiRight;
            WiiOne = defaultOptions.WiiOne;
            WiiTwo = defaultOptions.WiiTwo;
            WiiPlus = defaultOptions.WiiPlus;
            WiiMinus = defaultOptions.WiiMinus;
            NunC = defaultOptions.NunC;
            NunZ = defaultOptions.NunZ;
            NunUp = defaultOptions.NunUp;
            NunDown = defaultOptions.NunDown;
            NunLeft = defaultOptions.NunLeft;
            NunRight = defaultOptions.NunRight;

            // Also reset all player mappings (EN/FR: Réinitialiser aussi tous les mappings joueurs)
            ResetPlayerMappings(1);
            ResetPlayerMappings(2);
            ResetPlayerMappings(3);
            ResetPlayerMappings(4);
        }

        public void ResetPlayerMappings(int playerIndex)
        {
            var defaultMappings = PlayerMappings.CreateDefault(playerIndex);
            GetMappingsForPlayer(playerIndex).CopyFrom(defaultMappings);
        }

        private static string GetSettingsFilename()
        {
            return Path.Combine(Path.GetDirectoryName(typeof(VirtualSendKey).Assembly.Location), "settings.cfg");
        }

        [DefaultValue(LogLevel.INFO)]
        public LogLevel LoggingLevel { get; set; }

        private int _monitorId;

        [DefaultValue(0)]
        public int MonitorId
        {
            get { return _monitorId; }
            set
            {
                if (_monitorId == value) return;
                _monitorId = value;
                ScreenGeometryCache.Invalidate();
            }
        }
        
        [DefaultValue(-1)]
        public float CalibrationTop { get; set; }
        
        [DefaultValue(-1)]
        public float CalibrationLeft { get; set; }

        [DefaultValue(-1)]
        public float CalibrationCenterX { get; set; }

        [DefaultValue(-1)]
        public float CalibrationCenterY { get; set; }

        // Emulator restart options (EN/FR: Options redémarrage émulateur)
        [DefaultValue(true)]
        public bool RestartOnDolphin { get; set; }
        [DefaultValue(true)]
        public bool RestartOnCemu { get; set; }

        [DefaultValue("")]
        public string TwoWiimoteBarCalibrationP1 { get; set; }

        [DefaultValue("")]
        public string TwoWiimoteBarCalibrationP2 { get; set; }

        [DefaultValue("")]
        public string FourCornersCalibrationP1 { get; set; }

        [DefaultValue("")]
        public string FourCornersCalibrationP2 { get; set; }

        // PER-PLAYER CALIBRATION (EN/FR: Calibration par joueur)
        // Each player can have their own screen calibration for independent positioning
        // (EN/FR: Chaque joueur peut avoir sa propre calibration d'écran pour positionnement indépendant)
        
        // Player 1
        [DefaultValue(-1f)]
        public float CalibrationTopP1 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationLeftP1 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationCenterXP1 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationCenterYP1 { get; set; }

        // Player 2
        [DefaultValue(-1f)]
        public float CalibrationTopP2 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationLeftP2 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationCenterXP2 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationCenterYP2 { get; set; }

        // Player 3
        [DefaultValue(-1f)]
        public float CalibrationTopP3 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationLeftP3 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationCenterXP3 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationCenterYP3 { get; set; }

        // Player 4
        [DefaultValue(-1f)]
        public float CalibrationTopP4 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationLeftP4 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationCenterXP4 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationCenterYP4 { get; set; }

        // 3-POINT CALIBRATION EXTENSION (EN/FR: Extension calibration 3-points)
        // Adds TopRight and BottomRight for improved large screen coverage
        // Compatible with existing CenterX/CenterY (migration automatic)
        // (EN/FR: Ajoute TopRight et BottomRight pour meilleur couverture grands écrans)
        
        // Player 1 - 4-Point Calibration (TL, TR, BR, BL)
        [DefaultValue(-1f)]
        public float CalibrationTopRightXP1 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationTopRightYP1 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomRightXP1 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomRightYP1 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomLeftXP1 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomLeftYP1 { get; set; }

        // Player 2 - 4-Point Calibration (TL, TR, BR, BL)
        [DefaultValue(-1f)]
        public float CalibrationTopRightXP2 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationTopRightYP2 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomRightXP2 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomRightYP2 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomLeftXP2 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomLeftYP2 { get; set; }

        // Player 3 - 4-Point Calibration (TL, TR, BR, BL)
        [DefaultValue(-1f)]
        public float CalibrationTopRightXP3 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationTopRightYP3 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomRightXP3 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomRightYP3 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomLeftXP3 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomLeftYP3 { get; set; }

        // Player 4 - 4-Point Calibration (TL, TR, BR, BL)
        [DefaultValue(-1f)]
        public float CalibrationTopRightXP4 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationTopRightYP4 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomRightXP4 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomRightYP4 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomLeftXP4 { get; set; }
        [DefaultValue(-1f)]
        public float CalibrationBottomLeftYP4 { get; set; }


        [DefaultValue(true)]
        public bool DetectDolphinbar { get; set; }

        // Permissive calibration mode for WiimoteBar on very large screens
        // Allows 3-point calibration when 4th corner is unreachable (extrapolates missing point)
        // (EN/FR: Mode calibration permissif pour WiimoteBar sur très grands écrans - extrapole point manquant)
        [DefaultValue(false)]
        public bool PermissiveWiimoteBarCalibration { get; set; }

        // [V59-FIX-4e] EN: PNP-Hybrid per-player state. ScreenDiagonalInches was REMOVED
        //     (user decision — it only fed one log line; the ratio-based corrections
        //     never consume it). IROffsetMM / PnPCalibrationDistance / PnPEffectiveFocal
        //     are per-player (persisted with the calibration).
        //     FR: État PNP-Hybrid par joueur. ScreenDiagonalInches a été SUPPRIMÉE
        //     (décision user — elle ne nourrissait qu'une ligne de log ; les
        //     corrections par ratio ne la consomment jamais). IROffsetMM /
        //     PnPCalibrationDistance / PnPEffectiveFocal sont par joueur
        //     (persistées avec la calibration).

        // [V59-FIX-9] EN: Enables the hybrid PnP distance correction on the
        //     "Two Wiimote Bars (Or Blacom)" layout (user-requested checkbox — kept
        //     only if conclusive). Serialized (public property).
        //     FR: Active la correction de distance PnP hybride sur le layout
        //     « Two Wiimote Bars (Or Blacom) » (case demandée par l'user — conservée
        //     seulement si concluante). Sérialisée (propriété publique).
        [DefaultValue(false)]
        public bool TwoBarHybridPnp { get; set; }

        // [V59-FIX-11] EN: The Wiimote Bar hybrid checkbox — when ON, the Wiimote Bar
        //     layout behaves as PNP-Hybrid at runtime (GetEffectiveLedLayout), without
        //     a separate dropdown entry (user decision: 4 layouts, hybrid via checkbox).
        //     FR: La case hybride du layout Wiimote Bar — quand ON, le layout Wiimote
        //     Bar se comporte comme PNP-Hybrid à l'exécution (GetEffectiveLedLayout),
        //     sans entrée séparée dans le dropdown (décision user : 4 layouts, hybride
        //     via case à cocher).
        [DefaultValue(false)]
        public bool WiimoteBarHybridPnp { get; set; }

        // [V60-FIX-5] EN: The last app version the user has SEEN. When the assembly
        //     version differs (an update was installed), Program.cs shows the
        //     ChangelogDialog, then stores the new version here. Serialized.
        //     FR: La dernière version de l'app que l'utilisateur a VUE. Quand la
        //     version d'assembly diffère (une mise à jour a été installée), Program.cs
        //     affiche le ChangelogDialog, puis stocke la nouvelle version ici.
        //     Sérialisée.
        [DefaultValue("")]
        public string LastAppVersionSeen { get; set; }

        // [V59-FIX-17] EN: Wiimote Bar PnP-Hybrid — edge-extrapolation opt-in. When ON,
        //     losing one sensor-bar LED at the screen edge keeps the cursor moving via
        //     a linear delta (same as the standard Wiimote Bar mode). The 3D PnP
        //     corrections are skipped automatically (distance requires 2 LEDs;
        //     ApplyPnpCorrections returns immediately when currentDist < 0.1 m).
        //     When OFF (default / strict PnP), any LED loss freezes the cursor instead
        //     of extrapolating — prevents the extrapolated position from corrupting
        //     the PnP reference during calibration or drifting during gameplay.
        //     FR: PnP-Hybrid Wiimote Bar — extrapolation bord d'écran opt-in. Activé,
        //     perdre une LED en bord de champ maintient le curseur en mouvement par
        //     delta linéaire (même logique que le mode Wiimote Bar standard). Les
        //     corrections 3D PnP sont sautées automatiquement (la distance requiert
        //     2 LEDs ; ApplyPnpCorrections retourne immédiatement si currentDist < 0,1 m).
        //     Désactivé (défaut / PnP strict), toute perte de LED fige le curseur.
        [DefaultValue(false)]
        public bool WiimoteBarPnpEdgeExtrapolation { get; set; }

        // [V59-FIX-13] EN: TwoWiimoteBars calibration data — SERIALIZED per player.
        //     31 floats per player: 5 top-bar midpoints (X,Y), 5 bottom-bar midpoints
        //     (X,Y), 5 Double-T centers (X,Y), 1 pair separation. The homography is
        //     REBUILT from these on load (no need to persist the 8x8 matrix).
        //     FR: Données de calibration TwoWiimoteBars — SÉRIALISÉES par joueur.
        //     31 floats par joueur : 5 milieux barre haute (X,Y), 5 milieux barre basse
        //     (X,Y), 5 centres Double-T (X,Y), 1 séparation de paire. L'homographie est
        //     RECONSTRUITE depuis ces données au chargement (pas besoin de persister
        //     la matrice 8x8).
        public float[] TwbCalDataPlayers { get; set; } = new float[124]; // 4 × 31

        public float[] GetTwbCalData(int playerIndex)
        {
            if (TwbCalDataPlayers == null || TwbCalDataPlayers.Length < 124)
                TwbCalDataPlayers = new float[124];
            if (playerIndex < 1 || playerIndex > 4) return null;
            float[] d = new float[31];
            Array.Copy(TwbCalDataPlayers, (playerIndex - 1) * 31, d, 0, 31);
            return d;
        }

        public void SetTwbCalData(int playerIndex, float[] data)
        {
            if (TwbCalDataPlayers == null || TwbCalDataPlayers.Length < 124)
                TwbCalDataPlayers = new float[124];
            if (playerIndex < 1 || playerIndex > 4 || data == null || data.Length < 31) return;
            Array.Copy(data, 0, TwbCalDataPlayers, (playerIndex - 1) * 31, 31);
        }

        // [V59-FIX-11] EN: The EFFECTIVE LED layout — Wiimote Bar + the hybrid checkbox
        //     behaves as PNP-Hybrid. All runtime checks must use this (not LEDLayout).
        //     FR: Le layout LED EFFECTIF — Wiimote Bar + la case hybride se comporte
        //     comme PNP-Hybrid. Tous les contrôles d'exécution doivent l'utiliser
        //     (pas LEDLayout).
        public LEDLayoutType GetEffectiveLedLayout()
        {
            return (LEDLayout == LEDLayoutType.WiimoteBar && WiimoteBarHybridPnp)
                ? LEDLayoutType.WiimoteBarPnP
                : LEDLayout;
        }

        // [V59-FIX-10] EN: Declared-geometry mode (PNP-Hybrid only). When enabled, the
        //     user declares the physical setup (LED spacing in mm, lens FOV in
        //     degrees) and the distance becomes METRIC (accurate meters + precision
        //     forecast + exact IR-offset). When disabled: the hardware-agnostic
        //     ratio-based approximation (unchanged). GLOBAL (same physical setup for
        //     all players). Serialized.
        //     FR: Mode « géométrie déclarée » (PNP-Hybrid uniquement). Activé,
        //     l'utilisateur déclare son installation physique (écartement LED en mm,
        //     FOV de la lentille en degrés) et la distance devient MÉTRIQUE (mètres
        //     exacts + prévision de précision + IR offset exact). Désactivé :
        //     l'approximation par ratios matériel-agnostique (inchangée). GLOBAL
        //     (même installation pour tous les joueurs). Sérialisé.
        [DefaultValue(false)]
        public bool PnpDeclareGeometry { get; set; }
        [DefaultValue(200f)]
        public float PnpLedSpacingMM { get; set; }
        // [V59-FIX-23] EN: Removed [DefaultValue(45f)] — XmlSerializer must ALWAYS persist
        //     PnpLensFovDeg to settings.cfg, otherwise values matching the attribute are
        //     omitted and revert to constructor default (33f) on restart!
        public float PnpLensFovDeg { get; set; } = 38f; // [V59-FIX-28] Default 38 deg (measured Wiimote sensor baseline)

        // [V70-PNP-REPROJECTION] EN: opt-in projective distance correction for PnP Hybrid: the
        //     RAW IR measurement is brought back to its calibration-distance equivalent BEFORE
        //     the bilinear mapping (same mechanism as the single Wiimote Bar IR normalization),
        //     instead of scaling the screen output afterwards. Compare A/B with it off (the
        //     default, historical behaviour).
        //     FR: correction projective de distance optionnelle (PnP Hybride) : la MESURE IR
        //     brute est ramenée à son équivalent à la distance de calibration AVANT le mapping
        //     bilinéaire (même mécanisme que la normalisation IR du layout 1 Wiimote Bar), au
        //     lieu de mettre à l'échelle la sortie écran ensuite. Comparer A/B avec l'option
        //     désactivée (défaut = comportement historique).
        [DefaultValue(false)]
        public bool PnpProjectiveCorrection { get; set; }

        // [V59-FIXES] EN: PnP per-player state, SERIALIZED in settings.cfg via public
        //     arrays (XmlSerializer only persists public members — the previous private
        //     backing fields were silently lost on every restart). Index = P1..P4.
        //     Old settings.cfg files simply lack these elements → initializers apply.
        //     FR: État PnP par joueur, SÉRIALISÉ dans settings.cfg via des tableaux
        //     publics (XmlSerializer ne persiste que les membres publics — les anciens
        //     champs privés étaient silencieusement perdus à chaque relance). Index = P1..P4.
        //     Les vieux settings.cfg n'ont simplement pas ces éléments → initializers.
        public bool[] PnpUseFisheyePlayers { get; set; } = new bool[4];
        public float[] PnpIROffsetMMPlayers { get; set; } = new float[] { 30f, 30f, 30f, 30f };
        public float[] PnpCalDistPlayers { get; set; } = new float[4];
        public float[] PnpFocalPlayers { get; set; } = new float[4];

        // [V70-AIM-CM-FIX] EN: reference distance (meters) of the PLAIN Wiimote Bar layout,
        //     computed at the end of a calibration from the IR span (spacing × focal / span) and
        //     persisted so the "pointer vs barrel (cm)" conversion keeps working after a restart
        //     (the in-memory calibration span is lost on restart).
        // FR: distance de RÉFÉRENCE (mètres) du layout Wiimote Bar simple, calculée en fin de
        //     calibration depuis le span IR (écartement × focale / span) et persistée pour que la
        //     conversion « pointeur vs canon (cm) » continue de fonctionner après un redémarrage
        //     (le span de calibration en mémoire est perdu au redémarrage).
        // [V70-AIM-CM-IGNORE] EN: XmlIgnore at the user's request — this setting is NOT written to
        //     settings.cfg anymore (it stays usable for the current session only). The property
        //     itself is kept so the existing UI/engine code keeps compiling.
        // FR: XmlIgnore à la demande de l'utilisateur — ce réglage n'est PLUS écrit dans
        //     settings.cfg (il ne vaut que pour la session en cours). La propriété est conservée
        //     pour que le code UI/moteur existant compile toujours.
        [XmlIgnore]
        public float[] WbRefDistPlayers { get; set; } = new float[4];

        /// <summary>EN: reference distance (m) of the plain Wiimote Bar calibration.
        /// FR: distance de référence (m) de la calibration Wiimote Bar simple.</summary>
        public float GetWbReferenceDistance(int playerIndex)
        {
            if (WbRefDistPlayers == null || WbRefDistPlayers.Length < 4)
                WbRefDistPlayers = new float[4];
            if (playerIndex >= 1 && playerIndex <= 4) return WbRefDistPlayers[playerIndex - 1];
            return 0f;
        }

        /// <summary>EN: set the plain Wiimote Bar reference distance (m).
        /// FR: règle la distance de référence (m) Wiimote Bar simple.</summary>
        public void SetWbReferenceDistance(int playerIndex, float value)
        {
            if (WbRefDistPlayers == null || WbRefDistPlayers.Length < 4)
                WbRefDistPlayers = new float[4];
            if (playerIndex >= 1 && playerIndex <= 4) WbRefDistPlayers[playerIndex - 1] = value;
        }

        // [V70-PNP-AIM-CONVENTION] EN: pointer vs the gun's mechanical aim line, in
        //     CENTIMETERS AT THE SCREEN (positive = pointer above the line). A constant
        //     screen offset chosen by the player so the pointer sits in front of the gun tip.
        //     Default 0 = the calibration's own convention (pointer on the aim line).
        //     [V70-PNP-CENTER-REVERT] note: the previous CENTER calibration point storage was
        //     removed (no gain) — a leftover <PnpCenterPlayers> element in settings.cfg is
        //     simply ignored by the XmlSerializer.
        // FR: pointeur vs ligne de visée mécanique du gun, en CENTIMÈTRES À L'ÉCRAN
        //     (positif = pointeur au-dessus de la ligne). Décalage d'écran constant choisi par
        //     le joueur pour placer le pointeur devant le bout du canon. Défaut 0 = convention
        //     de la calibration (pointeur sur la ligne de visée).
        //     [V70-PNP-CENTER-REVERT] : le stockage du point CENTRE de calibration a été retiré
        //     (aucun gain) — un élément <PnpCenterPlayers> résiduel dans settings.cfg est
        //     simplement ignoré par le XmlSerializer.
        // [V70-AIM-CM-IGNORE] EN: XmlIgnore at the user's request — not persisted in settings.cfg
        //     (session-only value); the property remains so the existing UI keeps working.
        //     A leftover <PnpAimOffsetCMPlayers> element in settings.cfg is simply ignored by the
        //     XmlSerializer (and stripped on the next save via the unknown-element handler).
        // FR: XmlIgnore à la demande de l'utilisateur — non persisté dans settings.cfg (valeur de
        //     session uniquement) ; la propriété reste pour que l'UI existante fonctionne. Un
        //     élément <PnpAimOffsetCMPlayers> résiduel est ignoré par le XmlSerializer (et retiré
        //     à la prochaine sauvegarde via le gestionnaire d'éléments inconnus).
        [XmlIgnore]
        public float[] PnpAimOffsetCMPlayers { get; set; } = new float[4];

        /// <summary>EN: pointer vs barrel offset (cm at the screen).
        /// FR: offset pointeur vs canon (cm à l'écran).</summary>
        public float GetPnpAimOffsetCM(int playerIndex)
        {
            if (PnpAimOffsetCMPlayers == null || PnpAimOffsetCMPlayers.Length < 4)
                PnpAimOffsetCMPlayers = new float[4];
            if (playerIndex >= 1 && playerIndex <= 4)
            {
                float v = PnpAimOffsetCMPlayers[playerIndex - 1];
                if (v < -20f) v = -20f;
                if (v > 20f) v = 20f;
                return v;
            }
            return 0f;
        }

        /// <summary>EN: set the pointer vs barrel offset (cm). FR: règle l'offset (cm).</summary>
        public void SetPnpAimOffsetCM(int playerIndex, float value)
        {
            if (PnpAimOffsetCMPlayers == null || PnpAimOffsetCMPlayers.Length < 4)
                PnpAimOffsetCMPlayers = new float[4];
            if (playerIndex >= 1 && playerIndex <= 4)
            {
                if (value < -20f) value = -20f;
                if (value > 20f) value = 20f;
                PnpAimOffsetCMPlayers[playerIndex - 1] = value;
            }
        }

        public float GetIROffsetMM(int playerIndex)
        {
            if (PnpIROffsetMMPlayers == null || PnpIROffsetMMPlayers.Length < 4)
                PnpIROffsetMMPlayers = new float[] { 30f, 30f, 30f, 30f };
            if (playerIndex >= 1 && playerIndex <= 4) return PnpIROffsetMMPlayers[playerIndex - 1];
            return 30f;
        }

        public void SetIROffsetMM(int playerIndex, float value)
        {
            if (PnpIROffsetMMPlayers == null || PnpIROffsetMMPlayers.Length < 4)
                PnpIROffsetMMPlayers = new float[] { 30f, 30f, 30f, 30f };
            if (playerIndex >= 1 && playerIndex <= 4) PnpIROffsetMMPlayers[playerIndex - 1] = value;
        }

        public bool GetPnpUseFisheye(int playerIndex)
        {
            if (PnpUseFisheyePlayers == null || PnpUseFisheyePlayers.Length < 4)
                PnpUseFisheyePlayers = new bool[4];
            if (playerIndex >= 1 && playerIndex <= 4) return PnpUseFisheyePlayers[playerIndex - 1];
            return false;
        }

        public void SetPnpUseFisheye(int playerIndex, bool value)
        {
            if (PnpUseFisheyePlayers == null || PnpUseFisheyePlayers.Length < 4)
                PnpUseFisheyePlayers = new bool[4];
            if (playerIndex >= 1 && playerIndex <= 4) PnpUseFisheyePlayers[playerIndex - 1] = value;
        }

        public float GetPnpCalibrationDistance(int playerIndex)
        {
            if (PnpCalDistPlayers == null || PnpCalDistPlayers.Length < 4)
                PnpCalDistPlayers = new float[4];
            if (playerIndex >= 1 && playerIndex <= 4) return PnpCalDistPlayers[playerIndex - 1];
            return 0f;
        }

        public void SetPnpCalibrationDistance(int playerIndex, float value)
        {
            if (PnpCalDistPlayers == null || PnpCalDistPlayers.Length < 4)
                PnpCalDistPlayers = new float[4];
            if (playerIndex >= 1 && playerIndex <= 4) PnpCalDistPlayers[playerIndex - 1] = value;
        }

        public float GetPnpEffectiveFocal(int playerIndex)
        {
            if (PnpFocalPlayers == null || PnpFocalPlayers.Length < 4)
                PnpFocalPlayers = new float[4];
            if (playerIndex >= 1 && playerIndex <= 4) return PnpFocalPlayers[playerIndex - 1];
            return 0f;
        }

        public void SetPnpEffectiveFocal(int playerIndex, float value)
        {
            if (PnpFocalPlayers == null || PnpFocalPlayers.Length < 4)
                PnpFocalPlayers = new float[4];
            if (playerIndex >= 1 && playerIndex <= 4) PnpFocalPlayers[playerIndex - 1] = value;
        }


        [DefaultValue(true)]
        public bool DetectBlueTooth { get; set; }

        [DefaultValue(true)]
        public bool ShowNotifications { get; set; }

        [DefaultValue(5)]
        public int IRSensitivity { get; set; }

        [DefaultValue(true)]
        public bool Enable4Players { get; set; }

        [DefaultValue(true)]
        public bool FirstRun { get; set; }

        public bool ShowSetupWizard { get; set; }

        // [V57n] EN: Global UI zoom percentage applied to EVERY window/page at creation
        //     time (80..150, step 10, default 100). The -/+ buttons on the Wiimote4Guns
        //     home page adjust it and reopen the interface; every other window picks the
        //     new value at its next open. Scaling happens at CREATION (never live) so no
        //     open window ever ends up in a corrupted layout state.
        //     FR: Pourcentage de zoom UI global appliqué à CHAQUE fenêtre/page au moment de
        //     sa création (80..150, pas de 10, défaut 100). Les boutons −/+ de la page
        //     d'accueil Wiimote4Guns l'ajustent et rouvrent l'interface ; toute autre
        //     fenêtre prend la nouvelle valeur à sa prochaine ouverture. Le scale se fait
        //     à la CRÉATION (jamais en live) pour qu'aucune fenêtre ouverte ne se retrouve
        //     dans un état de mise en page corrompu.
        [DefaultValue(100)]
        public int UiScalePercent { get; set; }

        // [V57k] EN: Version of the installed WiimoteGun.Service seen at the previous
        //     app start. When the service is updated from a pre-3.0.0.24 version to
        //     3.0.0.24+, the Setup Wizard is re-shown once (new UMDF2 wizard content).
        //     FR: Version du WiimoteGun.Service installé vue au démarrage précédent de
        //     l'app. Quand le service passe d'une version pré-3.0.0.24 à 3.0.0.24+, le
        //     Setup Wizard est ré-affiché une fois (nouveau contenu wizard UMDF2).
        [DefaultValue("")]
        public string LastServiceVersionSeen { get; set; }

        [DefaultValue(true)]
        public bool UseSharedKeyboard { get; set; }

        [DefaultValue(false)]
        [Obsolete("Use per-hotkey IsShared property instead.")]
        public bool UseSharedHotkeys { get; set; }

        // Keyboard Device ID forcing for TeknoParrot compatibility (EN/FR: Forçage des Device ID clavier pour compatibilité TeknoParrot)
        // Set to 0 for auto-detect, or 1-10 to force a specific keyboard Device ID (EN/FR: 0 pour auto-détection, ou 1-10 pour forcer un Device ID)
        [DefaultValue(0)]
        public int ForceKeyboardDeviceIdP1 { get; set; }
        
        [DefaultValue(0)]
        public int ForceKeyboardDeviceIdP2 { get; set; }
        
        [DefaultValue(0)]
        public int ForceKeyboardDeviceIdP3 { get; set; }
        
        [DefaultValue(0)]
        public int ForceKeyboardDeviceIdP4 { get; set; }

        // Enable verbose keyboard debug logging for troubleshooting (EN/FR: Activer les logs détaillés clavier pour dépannage)
        [DefaultValue(false)]
        public bool KeyboardDebugMode { get; set; }

        // Disable Motion Plus and Accelerometer for problematic Wiimote models (EN/FR: Désactiver MP et Accel pour modèles problématiques)
        // When True, disables Motion Plus activation and accelerometer processing to prevent phantom inputs
        // (EN/FR: Quand True, désactive l'activation MP et le traitement accel pour éviter les inputs fantômes)
        // No DefaultValue to force serialization in XML for migration (EN/FR: Pas de DefaultValue pour forcer la sérialisation XML)
        public bool DisableMotionPlusAndAccelerometer { get; set; }


        // EN: One-time migration version stamp introduced in v2.3.5.26.
        // Null/empty = migration not yet done (old config). "2.3.5.26" = migration done, never auto-modify again.
        // This replaces the former MpDisableMigratedToV2326 bool (kept in XML for compat but ignored).
        // FR: Tampon de version de migration unique introduit en v2.3.5.26.
        // Null/vide = migration pas encore faite (ancien config). "2.3.5.26" = migration faite, jamais réauto-modifié.
        public string MpDisableMigratedVersion { get; set; }

        // EN: Legacy bool flag kept for XML backward compatibility (ignored in logic - superseded by MpDisableMigratedVersion)
        // FR: Ancien flag bool conservé pour compatibilité XML (ignoré en logique - remplacé par MpDisableMigratedVersion)
        public bool MpDisableMigratedToV2326 { get; set; }

        // LED layout type for calibration (EN/FR: Type de disposition LED pour calibration)
        // Determines how IR sensors are positioned and how position is calculated
        // (EN/FR: Détermine comment les capteurs IR sont positionnés et comment la position est calculée)
        // (EN/FR: Détermine comment les capteurs IR sont positionnés et comment la position est calculée)


        [DefaultValue(LEDLayoutType.WiimoteBar)]
        public LEDLayoutType LEDLayout { get; set; }

        public ButtonAction WiiA { get; set; }
        public ButtonAction WiiB { get; set; }
        public ButtonAction WiiUp { get; set; }
        public ButtonAction WiiDown { get; set; }
        public ButtonAction WiiLeft { get; set; }
        public ButtonAction WiiRight { get; set; }
        public ButtonAction WiiOne { get; set; }
        public ButtonAction WiiTwo { get; set; }
        public ButtonAction WiiPlus { get; set; }
        public ButtonAction WiiMinus { get; set; }
        public ButtonAction NunC { get; set; }
        public ButtonAction NunZ { get; set; }
        public ButtonAction NunUp { get; set; }
        public ButtonAction NunDown { get; set; }
        public ButtonAction NunLeft { get; set; }
        public ButtonAction NunRight { get; set; }

        // Removed DefaultValue to ensure empty strings are serialized to XML
        // This allows "None (Auto)" setting to persist correctly
        public string PreferredMacP1 { get; set; }
        public string PreferredMacP2 { get; set; }
        public string PreferredMacP3 { get; set; }
        public string PreferredMacP4 { get; set; }

        // Preferred Mouse Hardware ID (VID/PID) per player (EN/FR: ID Matériel Souris Préféré par joueur)
        public string PreferredMouseIdP1 { get; set; }
        public string PreferredMouseIdP2 { get; set; }
        public string PreferredMouseIdP3 { get; set; }
        public string PreferredMouseIdP4 { get; set; }

        // Preferred keyboard hardware ID per player (EN/FR: ID matériel clavier préféré par joueur)
        public string PreferredKeyboardIdP1 { get; set; }
        public string PreferredKeyboardIdP2 { get; set; }
        public string PreferredKeyboardIdP3 { get; set; }
        public string PreferredKeyboardIdP4 { get; set; }

        // Per-player button mappings (EN/FR: Mappings de boutons par joueur)
        public PlayerMappings P1Mappings { get; set; }
        public PlayerMappings P2Mappings { get; set; }
        public PlayerMappings P3Mappings { get; set; }
        public PlayerMappings P4Mappings { get; set; }

        // Per-player hotkey profiles (EN/FR: Profils hotkeys par joueur)
        public HotkeyProfile HotkeyProfileP1 { get; set; }
        public HotkeyProfile HotkeyProfileP2 { get; set; }
        public HotkeyProfile HotkeyProfileP3 { get; set; }
        public HotkeyProfile HotkeyProfileP4 { get; set; }

        // Gun4IR Calibration Data (Serialized as "X1,Y1|X2,Y2|...")
        public string CalibrationGun4IR_P1 { get; set; }
        public string CalibrationGun4IR_P2 { get; set; }
        public string CalibrationGun4IR_P3 { get; set; }
        public string CalibrationGun4IR_P4 { get; set; }

        // 2-Wiimote Bar Calibration (Top/Bottom) - 5 points: Center + 4 Corners
        // (EN/FR: Calibration 2 Wiimote Bars - 5 points : Centre + 4 Coins)
        public string CalibrationTwoWiimoteBar_P1 { get; set; }
        public string CalibrationTwoWiimoteBar_P2 { get; set; }
        public string CalibrationTwoWiimoteBar_P3 { get; set; }
        public string CalibrationTwoWiimoteBar_P4 { get; set; }

        // 4 Corner LEDs Calibration - 5 points: Center + 4 Corners  
        // (EN/FR: Calibration 4 LEDs Coins - 5 points : Centre + 4 Coins)
        public string CalibrationFourCorners_P1 { get; set; }
        public string CalibrationFourCorners_P2 { get; set; }
        public string CalibrationFourCorners_P3 { get; set; }
        public string CalibrationFourCorners_P4 { get; set; }

        // Dynamic Perspective Mode per player (EN/FR: Mode Perspective Dynamique par joueur)
        [DefaultValue(false)]
        public bool UseDynamicPerspective_P1 { get; set; }
        [DefaultValue(false)]
        public bool UseDynamicPerspective_P2 { get; set; }
        [DefaultValue(false)]
        public bool UseDynamicPerspective_P3 { get; set; }
        [DefaultValue(false)]
        public bool UseDynamicPerspective_P4 { get; set; }

        // Vertical offset for Dynamic Perspective center (EN/FR: Offset vertical pour le centre Dynamic Perspective)
        public int DynamicPerspectiveOffsetY_P1 { get; set; }
        public int DynamicPerspectiveOffsetY_P2 { get; set; }
        public int DynamicPerspectiveOffsetY_P3 { get; set; }
        public int DynamicPerspectiveOffsetY_P4 { get; set; }

        // Horizontal offset for Dynamic Perspective center (EN/FR: Offset horizontal pour le centre Dynamic Perspective)
        public int DynamicPerspectiveOffsetX_P1 { get; set; }
        public int DynamicPerspectiveOffsetX_P2 { get; set; }
        public int DynamicPerspectiveOffsetX_P3 { get; set; }
        public int DynamicPerspectiveOffsetX_P4 { get; set; }

        // Weapon Recoil Rumble Settings (EN/FR: Paramètres vibration recul arme)
        public bool EnableWeaponRumble_P1 { get; set; }
        public bool EnableWeaponRumble_P2 { get; set; }
        public bool EnableWeaponRumble_P3 { get; set; }
        public bool EnableWeaponRumble_P4 { get; set; }

        // Allow continuous rumble when trigger held (EN/FR: Autoriser vibration continue si gâchette maintenue)
        public bool AllowContinuousRumble_P1 { get; set; }
        public bool AllowContinuousRumble_P2 { get; set; }
        public bool AllowContinuousRumble_P3 { get; set; }
        public bool AllowContinuousRumble_P4 { get; set; }

        // Rumble intensity (0-100%) (EN/FR: Intensité vibration)
        public int RumbleIntensity_P1 { get; set; }
        public int RumbleIntensity_P2 { get; set; }
        public int RumbleIntensity_P3 { get; set; }
        public int RumbleIntensity_P4 { get; set; }

        // Rumble duration per shot in milliseconds (EN/FR: Durée vibration par tir)
        public int RumbleDurationMs_P1 { get; set; }
        public int RumbleDurationMs_P2 { get; set; }
        public int RumbleDurationMs_P3 { get; set; }
        public int RumbleDurationMs_P4 { get; set; }

        // Repetition interval for continuous fire (ms) (EN/FR: Intervalle répétition tir continu)
        public int RumbleRepetitionMs_P1 { get; set; }
        public int RumbleRepetitionMs_P2 { get; set; }
        public int RumbleRepetitionMs_P3 { get; set; }
        public int RumbleRepetitionMs_P4 { get; set; }

        // Locked player slots — reserved for external devices like Gun4IR
        // (EN/FR: Slots joueur verrouillés — réservés pour périphériques externes comme Gun4IR)
        [DefaultValue(false)]
        public bool LockedSlot_P1 { get; set; }
        [DefaultValue(false)]
        public bool LockedSlot_P2 { get; set; }
        [DefaultValue(false)]
        public bool LockedSlot_P3 { get; set; }
        [DefaultValue(false)]
        public bool LockedSlot_P4 { get; set; }

        // IR Tracking Optimizations — optional, disabled by default
        // (EN/FR: Optimisations tracking IR — optionnelles, désactivées par défaut)
        [DefaultValue(false)]
        public bool EnableIRSmoothing { get; set; }

        [DefaultValue(1)]
        public int IRSmoothingStrength { get; set; } // 0=off, 1=minimal, 10=heavy (EN/FR: 0=désactivé, 1=minimal, 10=fort)

        // [V2 Model] Per-Wiimote-model settings: V2 = Wiimote Plus RVL-CNT-01-TR (MP Inside)
        // (EN/FR: Réglages par modèle de Wiimote : V2 = Wiimote Plus RVL-CNT-01-TR)
        [DefaultValue(1)]
        public int IRSmoothingStrengthV2 { get; set; } // V2 TR only, 0=off (EN/FR: uniquement V2 TR, 0=désactivé)

        [DefaultValue(false)]
        public bool EnableHomographyCache { get; set; } // Cache static homography matrix (EN/FR: Mise en cache matrice homographie statique)

        // Distance compensation for manual calibration modes only (NOT Dynamic/Auto mode)
        // Corrects cursor drift when player moves closer/farther from screen after calibration
        // (EN/FR: Compensation de distance pour modes calibration manuelle uniquement (PAS mode Automatique)
        // Corrige la dérive du curseur si le joueur s'approche/s'éloigne de l'écran après calibration)
        [DefaultValue(false)]
        public bool EnableDistanceCompensation { get; set; }

        [DefaultValue(false)]
        public bool UseIRExtrapolation { get; set; }

        [DefaultValue(0.5f)]
        public float IRExtrapolationStrength { get; set; }

        [DefaultValue(0.3f)]
        public float IRExtrapolationStrengthV2 { get; set; } // V2 TR only, 0=off (EN/FR: uniquement V2 TR, 0=désactivé)

        [DefaultValue(false)]
        public bool EnableVirtualPolling { get; set; }


        [DefaultValue(500)]
        public int VirtualPollingRate { get; set; } // 100-1000 Hz

        [DefaultValue(500)]
        public int VirtualPollingRateV2 { get; set; } // V2 TR only, 0 = off (EN/FR: uniquement V2 TR, 0 = off)

        // Gesture & Reload Settings (EN/FR: Paramètres Gestes & Rechargement)
        [DefaultValue(false)]
        public bool EnableOffScreenReload { get; set; }

        [DefaultValue(false)]
        public bool OffScreenReloadAuto { get; set; }

        /// <summary>
        /// EN: Global input action sent by AUTO off-screen reload (default: RightMouse).
        /// Can be overridden per player/profile via PlayerMappings.OffScreenAutoReloadActionOverride.
        /// FR: Action globale envoyée par le rechargement AUTO hors écran (défaut : RightMouse).
        /// Surchargeable par joueur/profil via PlayerMappings.OffScreenAutoReloadActionOverride.
        /// </summary>
        public ButtonAction OffScreenAutoReloadAction { get; set; }

        // [V61-FIX-6] AUTO off-screen reload: executables excluded from the trigger
        // (checked against the FOREGROUND process at the off-screen transition).
        // Built-in defaults: emulationstation.exe (RetroBat frontend) + explorer.exe
        // (Windows shell). Managed from Options > Gestures (no Save button: auto-save).
        // (EN/FR: Rechargement AUTO hors écran : exécutables exclus du déclencheur
        // (comparés au processus au PREMIER PLAN à la transition hors écran).
        // Défauts intégrés : emulationstation.exe (frontend RetroBat) + explorer.exe
        // (shell Windows). Gérés depuis Options > Gestures (auto-save, pas de bouton).)
        public System.Collections.Generic.List<OffScreenExeExclude> OffScreenAutoExcludes { get; set; }

        // [V61-FIX-10] EN: One-time-per-installation notice flag: the "UMDF2 first start"
        //     MessageBox (10s wait + reboot advice) shows ONCE and never again — it used
        //     to fire at EVERY relaunch while a Wiimote was still connected to Windows
        //     (the <300ms auto-reconnect beats the startup host activation and hits the
        //     connect guard). Persisted so updates with an existing settings.cfg never
        //     re-show it; a FRESH install (fresh settings.cfg) shows it once.
        //     FR: Flag d'avis UNE FOIS par installation : le MessageBox « premier
        //     démarrage UMDF2 » (attente 10s + conseil reboot) s'affiche UNE SEULE fois —
        //     il se déclenchait avant à CHAQUE relance quand une Wiimote restait connectée
        //     à Windows (la reconnexion <300ms bat l'activation d'hôte du startup et
        //     déclenche le garde-fou de connexion). Persisté : une mise à jour avec
        //     settings.cfg existant ne le ré-affiche jamais ; une installation FRAÎCHE
        //     (settings.cfg neuf) l'affiche une fois.
        public bool Umdf2FirstStartNoticeShown { get; set; }

        // [V55y] Reload rumble (vibration rechargement) — applies to ANY reload
        // (off-screen auto/trigger redirect, physical reload button, shake reload),
        // whether Off-Screen Reload is enabled or not. Per-profile overrides available
        // on the Mouse and GamePad mapping pages.
        // (EN/FR: Vibration rechargement — s'applique à TOUTE recharge (auto/redirect
        // hors écran, bouton reload physique, shake), que le Off-Screen Reload soit
        // activé ou non. Overrides par profil sur les pages mapping Souris et GamePad.)
        [DefaultValue(true)]
        public bool ReloadRumbleEnabled { get; set; }

        // EN/FR: 0-100 (% of the ON pulses of the rumble pattern)
        [DefaultValue(60)]
        public int ReloadRumbleIntensity { get; set; }

        // EN/FR: 0=Ratchet (mechanical), 1=Short (single pulse), 2=Long (continuous), 3=Custom (own tics)
        [DefaultValue(0)]
        public int ReloadRumbleStyle { get; set; }

        /// <summary>
        /// EN: Global input action that triggers the physical reload rumble (default: RightMouse).
        /// Can be overridden per player/profile via PlayerMappings.ReloadRumbleTriggerActionOverride.
        /// FR: Action globale qui déclenche la vibration de rechargement sur appui bouton (défaut : RightMouse).
        /// Surchargeable par joueur/profil via PlayerMappings.ReloadRumbleTriggerActionOverride.
        /// </summary>
        public ButtonAction ReloadRumbleTriggerAction { get; set; }

        // [V55z] Custom style parameters (used when ReloadRumbleStyle = 3)
        // (EN/FR: Paramètres du style personnalisé (utilisé quand ReloadRumbleStyle = 3))
        // EN/FR: Number of tics 1-10 (horizontal graduated slider in Options > Gestures)
        [DefaultValue(4)]
        public int ReloadRumbleCustomTicks { get; set; }

        // EN/FR: ON duration of each tic in ms (10-500)
        [DefaultValue(60)]
        public int ReloadRumbleCustomOnMs { get; set; }

        // EN/FR: OFF gap between tics in ms (10-500)
        [DefaultValue(90)]
        public int ReloadRumbleCustomOffMs { get; set; }

        // DEV ONLY: Hidden setting to enable experimental gestures (EN/FR: Paramètre caché pour gestes expérimentaux)
        // Must be manually set to true in XML config file (EN/FR: Doit être activé manuellement dans le fichier XML)
        [DefaultValue(false)]
        public bool EnableDevGestures { get; set; }

        [DefaultValue(false)]
        public bool EnableShakeReload { get; set; }

        [DefaultValue(2)]
        public int ShakeSensitivity { get; set; } // 0=Very Low, 1=Low, 2=Medium, 3=High (EN/FR: 0=Très Bas)

        [DefaultValue(false)]
        public bool ShakeFromNunchuk { get; set; } // false=Wiimote, true=Nunchuk

        [DefaultValue(false)]
        public bool EnableGrenadeGesture { get; set; }
        
        [DefaultValue(false)]
        public bool GrenadeFromNunchuk { get; set; } // false=Wiimote Y-axis, true=Nunchuk Y-axis

        // Mouse Mode (SendInput vs RawInput) (EN/FR: Mode Souris (SendInput vs RawInput))
        [DefaultValue(MouseMode.RawInput)]
        public MouseMode DefaultMouseMode { get; set; }

        private bool _useBinaryHidTransport = true;

        public bool UseBinaryHidTransport
        {
            get { return _useBinaryHidTransport; }
            set
            {
                if (_useBinaryHidTransport == value) return;
                _useBinaryHidTransport = value;
                HidTransportSettings.Refresh(this);
            }
        }
        


        [XmlElement]
        public bool DisableDolphinBarHidBlocklist { get; set; }

        // Auto-lock VMulti devices to Player 1 and 2 (EN/FR: Verrouiller auto périphériques VMulti aux Player 1 et 2)
        // When enabled, VMulti2 (VID_002F) is locked to P1 and VMulti1 (VID_00FF) is locked to P2
        // (EN/FR: Si activé, VMulti2 (VID_002F) verrouillé au P1 et VMulti1 (VID_00FF) verrouillé au P2)
        [DefaultValue(true)]
        public bool AutoLockVMultiDevices { get; set; }

        /// <summary>
        /// EN: Keep GamePad devices enabled even when Wiimotes are not connected.
        /// FR: Garder les périphériques GamePad activés même quand les Wiimotes ne sont pas connectées.
        /// Helps guarantee consistent DInput indexing at startup.
        /// </summary>
        public bool PersistentGamePads { get; set; }

        // ========== GamePad Mode Settings (EN/FR: Paramètres Mode GamePad) ==========
        
        /// <summary>
        /// EN: Enable GamePad mode in the Home button swap cycle (Mouse→Keyboard→GamePad→Disabled).
        /// FR: Activer le mode GamePad dans le cycle swap bouton Home (Mouse→Keyboard→GamePad→Disabled).
        /// Default: false (disabled, user must enable in options).
        /// </summary>
        [DefaultValue(false)]
        public bool EnableGamePadSwapMode { get; set; }

        /// <summary>
        /// EN: Enable special FPS mode with aggressive IR stretching in the swap cycle.
        /// FR: Activer le mode FPS spécial avec étirement IR agressif dans le cycle de swap.
        /// </summary>
        [DefaultValue(false)]
        public bool EnableFPSMode { get; set; }

        /// <summary>
        /// EN: [V55/V55o] Lock the current WiimoteGun mode when an ES game starts (prevent accidental
        /// mode switch via Home while playing). The mode is unlocked on game-end. Default is ON.
        /// FR: [V55/V55o] Verrouiller le mode WiimoteGun actuel au lancement d'un jeu ES (empêcher
        /// changement de mode accidentel via Home en jouant). Mode déverrouillé au game-end. Actif par défaut.
        /// </summary>
        [DefaultValue(true)]
        public bool LockModeOnGameStart { get; set; }

        /// <summary>
        /// EN: [V55] Auto Bluetooth reset via service when Wiimotes cannot connect.
        /// When enabled, if no Wiimote is detected within AutoBtResetDelaySeconds after
        /// startup (or after the last disconnect), the service is asked to do a BT
        /// adapter disable/re-enable cycle. Requires the WiimoteGun Helper Service.
        /// FR: [V55] Reset Bluetooth auto via service quand les Wiimotes ne peuvent pas se connecter.
        /// Si activé et qu'aucune Wiimote n'est détectée dans AutoBtResetDelaySeconds après
        /// le démarrage (ou le dernier déconnect), le service fait un cycle disable/enable BT.
        /// Nécessite le service WiimoteGun Helper.
        /// </summary>
        [DefaultValue(false)]
        public bool AutoBtResetOnFail { get; set; }

        /// <summary>
        /// EN: [V55] Delay (seconds) before triggering the auto BT reset when no Wiimote is found.
        /// FR: [V55] Délai (secondes) avant le reset BT auto si aucune Wiimote détectée.
        /// </summary>
        [DefaultValue(60)]
        public int AutoBtResetDelaySeconds { get; set; } = 60;

        // [V62-OutputRumble] EN/FR: local UDP receiver for OutputHooker game outputs, driving
        //     per-player rumble from in-game fire/ammo/reload/damage. Phase 1 = receive + log;
        //     the driven rumble bypass comes in Phase 2. Port must match the OutputHooker output.
        public bool OutputRumbleEnabled { get; set; } = false;
        public int OutputRumblePort { get; set; } = 41111;

        // [V62] EN/FR: when ON, ALL rumble is suppressed outside an ES game (before any game-start,
        //     and after game-end). Default OFF = rumble always active (unchanged). Useful so a
        //     setup that does NOT use OutputHooker / outputs stays quiet outside of games.
        public bool RumbleOnlyDuringGame { get; set; } = false;

        // [V62-OutputTab] EN/FR: output-driven rumble tuning (Options > Output tab).
        // [V62-OUTPUT-FIRE-100] EN/FR: fire intensity defaults to 100% - single shots must be
        //     clearly perceptible (the player can lower it per profile afterwards).
        //     FR: intensité de tir à 100% par défaut - les tirs coup par coup doivent être bien
        //     perceptibles (le joueur pourra la baisser ensuite, par profil).
        public int OutputRumbleFireIntensity { get; set; } = 100;
        // [V62-OUTPUT-DUR-100] EN/FR: fire length default 100 ms - a shorter pulse is barely felt
        //     (single-shot weapons especially). Adjustable per profile in the Rumble Output modal.
        //     FR: durée de tir par défaut 100 ms - une impulsion plus courte se ressent à peine
        //     (surtout en coup par coup). Réglable par profil dans la modale Rumble Output.
        public int OutputRumbleFireDurationMs { get; set; } = 100;
        public int OutputRumbleDamageIntensity { get; set; } = 100;
        public int OutputRumbleDamageDurationMs { get; set; } = 220;
        public bool OutputRumbleMuteOnEmpty { get; set; } = true;   // cut fire rumble when the magazine is empty
        public bool OutputHookerAutoStart { get; set; } = false;    // start OutputHooker with a Wiimote, stop when none

        /// <summary>
        /// EN: GamePad button and axis mappings per player.
        /// FR: Mappings boutons et axes GamePad par joueur.
        /// </summary>
        public GamePadMappings P1GamePadMappings { get; set; }
        public GamePadMappings P2GamePadMappings { get; set; }
        public GamePadMappings P3GamePadMappings { get; set; }
        public GamePadMappings P4GamePadMappings { get; set; }

        /// <summary>
        /// EN: Enable standalone mode (no RetroBat dependency, local profile folder).
        /// FR: Activer le mode autonome (pas de dépendance RetroBat, dossier de profil local).
        /// </summary>
        [DefaultValue(false)]
        public bool StandaloneMode { get; set; }

        /// <summary>
        /// EN: [V42] Enable the EmulationStation scripts integration (installs/keeps the
        /// game-start and system-selected scripts; uncheck removes them).
        /// FR: [V42] Active l'intégration des scripts EmulationStation (installe/conserve
        /// les scripts game-start et system-selected ; décocher les supprime).
        /// </summary>
        [DefaultValue(true)]
        public bool EsScriptsEnabled { get; set; }

        /// <summary>
        /// EN: [V42] Long-press on PLUS (any connected Wiimote) opens the profile tile modal.
        /// FR: [V42] Un appui long sur PLUS (n'importe quelle wiimote connectée) ouvre la
        /// modale en tuiles des profils.
        /// </summary>
        [DefaultValue(true)]
        public bool EsTileHotkeyEnabled { get; set; }

        /// <summary>
        /// EN: [V43/V55o] Long-press duration (ms) on PLUS before the tile modal opens.
        /// 3s default (reduced from 4s) so [+] can still be used without long wait.
        /// FR: [V43/V55o] Durée d'appui long (ms) sur PLUS avant l'ouverture de la modale en tuiles.
        /// 3s par défaut (réduit de 4s) pour une ouverture plus réactive sans déclenchement à tort.
        /// </summary>
        [DefaultValue(3000)]
        public int EsTileHotkeyDelayMs { get; set; }

        /// <summary>
        /// EN: Manual path for PCSX2 emulator.
        /// FR: Chemin manuel pour l'émulateur PCSX2.
        /// </summary>
        [DefaultValue("")]
        public string PCSX2Path { get; set; }

        /// <summary>
        /// EN: Manual path for DuckStation emulator.
        /// FR: Chemin manuel pour l'émulateur DuckStation.
        /// </summary>
        [DefaultValue("")]
        public string DuckStationPath { get; set; }

        /// <summary>
        /// EN: Manual path for Dolphin emulator.
        /// FR: Chemin manuel pour l'émulateur Dolphin.
        /// </summary>
        [DefaultValue("")]
        public string DolphinPath { get; set; }

        /// <summary>
        /// EN: Manual path for Cemu emulator.
        /// FR: Chemin manuel pour l'émulateur Cemu.
        /// </summary>
        [DefaultValue("")]
        public string CemuPath { get; set; }

        [DefaultValue(AutoStartMode.None)]
        public AutoStartMode AutoStart { get; set; }

        /// <summary>
        /// EN: Apply the current auto-start configuration (Registry or RetroBat script).
        /// FR: Appliquer la configuration actuelle de démarrage automatique (Registre ou script RetroBat).
        /// </summary>
        public void ApplyAutoStart()
        {
            // 1. Manage Windows Registry (Run key)
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (rk != null)
                    {
                        if (AutoStart == AutoStartMode.Windows)
                            rk.SetValue("WiimoteGun", typeof(Program).Assembly.Location);
                        else
                            rk.DeleteValue("WiimoteGun", false);
                    }
                }
            }
            catch (Exception ex)
            {
                SimpleLogger.Instance.Error("Failed to update Windows Registry for auto-start: " + ex.Message);
            }

            // 2. Manage RetroBat Startup Script
            try
            {
                string retroBatPath = RemapProfileManager.GetRetroBatPath();
                if (!string.IsNullOrEmpty(retroBatPath))
                {
                    // EN: New requested path: [RetroBatRoot]\emulationstation\.emulationstation\scripts\start
                    // FR: Nouveau chemin requis : [RetroBatRoot]\emulationstation\.emulationstation\scripts\start
                    string scriptDir = Path.Combine(retroBatPath, "emulationstation", ".emulationstation", "scripts", "start");
            string scriptPath = Path.Combine(scriptDir, "Wiimote4Guns.bat");

            // EN: Cleanup old version script if it exists
            // FR: Nettoyage de l'ancienne version du script si elle existe
            try
            {
                string oldScriptPath = Path.Combine(retroBatPath, "emulationstation", "scripts", "system-startup", "wiimotegun.bat");
                if (File.Exists(oldScriptPath)) File.Delete(oldScriptPath);
            }
            catch { /* Ignore cleanup errors */ }

                    if (AutoStart == AutoStartMode.RetroBat)
                    {
                        if (!Directory.Exists(scriptDir))
                            Directory.CreateDirectory(scriptDir);

                        // EN: Generate script content with correct path and exit /b
                        // FR: Générer le contenu du script avec le bon chemin et exit /b
                        string exePath = typeof(Program).Assembly.Location;
                        string content = string.Format("@echo off{0}start \"\" \"{1}\"{0}exit /b", Environment.NewLine, exePath);
                        
                        File.WriteAllText(scriptPath, content, Encoding.UTF8);
                        SimpleLogger.Instance.Info("Created RetroBat auto-start script: " + scriptPath);
                    }
                    else
                    {
                        if (File.Exists(scriptPath))
                        {
                            File.Delete(scriptPath);
                            SimpleLogger.Instance.Info("Deleted RetroBat auto-start script: " + scriptPath);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SimpleLogger.Instance.Error("Failed to update RetroBat auto-start script: " + ex.Message);
            }
        }

        /// <summary>
        /// EN: Get GamePad mappings for a specific player (1-4).
        /// FR: Obtenir les mappings GamePad pour un joueur spécifique (1-4).
        /// </summary>
        public GamePadMappings GetGamePadMappingsForPlayer(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return P1GamePadMappings ?? (P1GamePadMappings = new GamePadMappings());
                case 2: return P2GamePadMappings ?? (P2GamePadMappings = new GamePadMappings());
                case 3: return P3GamePadMappings ?? (P3GamePadMappings = new GamePadMappings());
                case 4: return P4GamePadMappings ?? (P4GamePadMappings = new GamePadMappings());
                default: return new GamePadMappings();
            }
        }


        public WiimoteLib.Geometry.Point2F?[] GetGun4IRCalibration(int playerIndex)
        {
            string data = "";
            switch (playerIndex)
            {
                case 1: data = CalibrationGun4IR_P1; break;
                case 2: data = CalibrationGun4IR_P2; break;
                case 3: data = CalibrationGun4IR_P3; break;
                case 4: data = CalibrationGun4IR_P4; break;
            }

            var points = new WiimoteLib.Geometry.Point2F?[5];
            if (string.IsNullOrEmpty(data)) return points;

            var parts = data.Split('|');
            for (int i = 0; i < parts.Length && i < 5; i++)
            {
                var coords = parts[i].Split(',');
                if (coords.Length == 2 && 
                    float.TryParse(coords[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) && 
                    float.TryParse(coords[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
                {
                    points[i] = new WiimoteLib.Geometry.Point2F(x, y);
                }
            }
            return points;
        }

        public void SetGun4IRCalibration(int playerIndex, WiimoteLib.Geometry.Point2F?[] points)
        {
            if (points == null || points.Length < 5) return;

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) sb.Append("|");
                if (points[i].HasValue)
                    sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1}", points[i].Value.X, points[i].Value.Y));
                else
                    sb.Append("0,0"); 
            }
            string data = sb.ToString();

            switch (playerIndex)
            {
                case 1: CalibrationGun4IR_P1 = data; break;
                case 2: CalibrationGun4IR_P2 = data; break;
                case 3: CalibrationGun4IR_P3 = data; break;
                case 4: CalibrationGun4IR_P4 = data; break;
            }
        }

        // Get TwoWiimoteBar Calibration (Top/Bottom sensor bars)
        // (EN/FR: Obtenir calibration 2 Wiimote Bars)
        public WiimoteLib.Geometry.Point2F?[] GetTwoWiimoteBarCalibration(int playerIndex)
        {
            string data = "";
            switch (playerIndex)
            {
                case 1: data = CalibrationTwoWiimoteBar_P1; break;
                case 2: data = CalibrationTwoWiimoteBar_P2; break;
                case 3: data = CalibrationTwoWiimoteBar_P3; break;
                case 4: data = CalibrationTwoWiimoteBar_P4; break;
            }

            var points = new WiimoteLib.Geometry.Point2F?[5];
            if (string.IsNullOrEmpty(data)) return points;

            var parts = data.Split('|');
            for (int i = 0; i < parts.Length && i < 5; i++)
            {
                var coords = parts[i].Split(',');
                if (coords.Length == 2 && 
                    float.TryParse(coords[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) && 
                    float.TryParse(coords[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
                {
                    points[i] = new WiimoteLib.Geometry.Point2F(x, y);
                }
            }
            return points;
        }

        public WiimoteLib.Geometry.Point2F?[] GetFourCornersCalibration(int playerIndex)
        {
            string data = "";
            switch (playerIndex)
            {
                case 1: data = CalibrationFourCorners_P1; break;
                case 2: data = CalibrationFourCorners_P2; break;
                case 3: data = CalibrationFourCorners_P3; break;
                case 4: data = CalibrationFourCorners_P4; break;
            }

            var points = new WiimoteLib.Geometry.Point2F?[5];
            if (string.IsNullOrEmpty(data)) return points;

            var parts = data.Split('|');
            for (int i = 0; i < parts.Length && i < 5; i++)
            {
                var coords = parts[i].Split(',');
                if (coords.Length == 2 && 
                    float.TryParse(coords[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) && 
                    float.TryParse(coords[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
                {
                    points[i] = new WiimoteLib.Geometry.Point2F(x, y);
                }
            }
            return points;
        }

        public void SetFourCornersCalibration(int playerIndex, WiimoteLib.Geometry.Point2F?[] points)
        {
            if (points == null || points.Length < 5) return;

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) sb.Append("|");
                if (points[i].HasValue)
                    sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1}", points[i].Value.X, points[i].Value.Y));
                else
                    sb.Append("0,0"); 
            }
            string data = sb.ToString();

            switch (playerIndex)
            {
                case 1: CalibrationFourCorners_P1 = data; break;
                case 2: CalibrationFourCorners_P2 = data; break;
                case 3: CalibrationFourCorners_P3 = data; break;
                case 4: CalibrationFourCorners_P4 = data; break;
            }
        }

        public string GetPreferredMouseId(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return PreferredMouseIdP1;
                case 2: return PreferredMouseIdP2;
                case 3: return PreferredMouseIdP3;
                case 4: return PreferredMouseIdP4;
                default: return null;
            }
        }

        public string GetPreferredKeyboardId(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return PreferredKeyboardIdP1;
                case 2: return PreferredKeyboardIdP2;
                case 3: return PreferredKeyboardIdP3;
                case 4: return PreferredKeyboardIdP4;
                default: return null;
            }
        }

        public void SetPreferredKeyboardId(int playerIndex, string hardwareId)
        {
            switch (playerIndex)
            {
                case 1: PreferredKeyboardIdP1 = hardwareId; break;
                case 2: PreferredKeyboardIdP2 = hardwareId; break;
                case 3: PreferredKeyboardIdP3 = hardwareId; break;
                case 4: PreferredKeyboardIdP4 = hardwareId; break;
            }
            Save();
        }

        public void SetPreferredMouseId(int playerIndex, string hardwareId)
        {
            switch (playerIndex)
            {
                case 1: PreferredMouseIdP1 = hardwareId; break;
                case 2: PreferredMouseIdP2 = hardwareId; break;
                case 3: PreferredMouseIdP3 = hardwareId; break;
                case 4: PreferredMouseIdP4 = hardwareId; break;
            }
            Save();
        }

        // Set TwoWiimoteBar Calibration (Top/Bottom sensor bars)
        // (EN/FR: Définir calibration 2 Wiimote Bars)
        public void SetTwoWiimoteBarCalibration(int playerIndex, WiimoteLib.Geometry.Point2F?[] points)
        {
            if (points == null || points.Length < 5) return;

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) sb.Append("|");
                if (points[i].HasValue)
                    sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1}", points[i].Value.X, points[i].Value.Y));
                else
                    sb.Append("0,0"); 
            }
            string data = sb.ToString();

            switch (playerIndex)
            {
                case 1: CalibrationTwoWiimoteBar_P1 = data; break;
                case 2: CalibrationTwoWiimoteBar_P2 = data; break;
                case 3: CalibrationTwoWiimoteBar_P3 = data; break;
                case 4: CalibrationTwoWiimoteBar_P4 = data; break;
            }
        }

        // Get/Set Dynamic Perspective Mode (EN/FR: Récupérer/Définir Mode Perspective Dynamique)
        public bool GetUseDynamicPerspective(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return UseDynamicPerspective_P1;
                case 2: return UseDynamicPerspective_P2;
                case 3: return UseDynamicPerspective_P3;
                case 4: return UseDynamicPerspective_P4;
                default: return false;
            }
        }

        public void SetUseDynamicPerspective(int playerIndex, bool useDynamic)
        {
            switch (playerIndex)
            {
                case 1: UseDynamicPerspective_P1 = useDynamic; break;
                case 2: UseDynamicPerspective_P2 = useDynamic; break;
                case 3: UseDynamicPerspective_P3 = useDynamic; break;
                case 4: UseDynamicPerspective_P4 = useDynamic; break;
            }
            Save(); // Save immediately to persist the setting (EN/FR: Sauvegarder immédiatement pour persister le paramètre)
        }

        public int GetDynamicPerspectiveOffsetY(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return DynamicPerspectiveOffsetY_P1;
                case 2: return DynamicPerspectiveOffsetY_P2;
                case 3: return DynamicPerspectiveOffsetY_P3;
                case 4: return DynamicPerspectiveOffsetY_P4;
                default: return 0;
            }
        }

        public void SetDynamicPerspectiveOffsetY(int playerIndex, int offsetY)
        {
            // Clamp to reasonable range (EN/FR: Limiter à une plage raisonnable)
            offsetY = Math.Max(-200, Math.Min(200, offsetY));
            
            switch (playerIndex)
            {
                case 1: DynamicPerspectiveOffsetY_P1 = offsetY; break;
                case 2: DynamicPerspectiveOffsetY_P2 = offsetY; break;
                case 3: DynamicPerspectiveOffsetY_P3 = offsetY; break;
                case 4: DynamicPerspectiveOffsetY_P4 = offsetY; break;
            }
            Save(); // Save immediately to persist the setting (EN/FR: Sauvegarder immédiatement pour persister le paramètre)
        }

        public int GetDynamicPerspectiveOffsetX(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return DynamicPerspectiveOffsetX_P1;
                case 2: return DynamicPerspectiveOffsetX_P2;
                case 3: return DynamicPerspectiveOffsetX_P3;
                case 4: return DynamicPerspectiveOffsetX_P4;
                default: return 0;
            }
        }

        public void SetDynamicPerspectiveOffsetX(int playerIndex, int offsetX)
        {
            // Clamp to reasonable range (EN/FR: Limiter à une plage raisonnable)
            offsetX = Math.Max(-200, Math.Min(200, offsetX));
            
            switch (playerIndex)
            {
                case 1: DynamicPerspectiveOffsetX_P1 = offsetX; break;
                case 2: DynamicPerspectiveOffsetX_P2 = offsetX; break;
                case 3: DynamicPerspectiveOffsetX_P3 = offsetX; break;
                case 4: DynamicPerspectiveOffsetX_P4 = offsetX; break;
            }
            Save(); // Save immediately to persist the setting (EN/FR: Sauvegarder immédiatement pour persister le paramètre)
        }

        public bool GetEnableWeaponRumble(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return EnableWeaponRumble_P1;
                case 2: return EnableWeaponRumble_P2;
                case 3: return EnableWeaponRumble_P3;
                case 4: return EnableWeaponRumble_P4;
                default: return false;
            }
        }

        public bool GetAllowContinuousRumble(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return AllowContinuousRumble_P1;
                case 2: return AllowContinuousRumble_P2;
                case 3: return AllowContinuousRumble_P3;
                case 4: return AllowContinuousRumble_P4;
                default: return false;
            }
        }

        public int GetRumbleIntensity(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return RumbleIntensity_P1;
                case 2: return RumbleIntensity_P2;
                case 3: return RumbleIntensity_P3;
                case 4: return RumbleIntensity_P4;
                default: return 75;
            }
        }

        public int GetRumbleDurationMs(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return RumbleDurationMs_P1;
                case 2: return RumbleDurationMs_P2;
                case 3: return RumbleDurationMs_P3;
                case 4: return RumbleDurationMs_P4;
                default: return 60;
            }
        }

        public int GetRumbleRepetitionMs(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return RumbleRepetitionMs_P1;
                case 2: return RumbleRepetitionMs_P2;
                case 3: return RumbleRepetitionMs_P3;
                case 4: return RumbleRepetitionMs_P4;
                default: return 150;
            }
        }

        public void SetEnableWeaponRumble(int playerIndex, bool enabled)
        {
            switch (playerIndex)
            {
                case 1: EnableWeaponRumble_P1 = enabled; break;
                case 2: EnableWeaponRumble_P2 = enabled; break;
                case 3: EnableWeaponRumble_P3 = enabled; break;
                case 4: EnableWeaponRumble_P4 = enabled; break;
            }
        }

        public void SetRumbleIntensity(int playerIndex, int intensity)
        {
            switch (playerIndex)
            {
                case 1: RumbleIntensity_P1 = intensity; break;
                case 2: RumbleIntensity_P2 = intensity; break;
                case 3: RumbleIntensity_P3 = intensity; break;
                case 4: RumbleIntensity_P4 = intensity; break;
            }
        }

        public void SetRumbleDurationMs(int playerIndex, int durationMs)
        {
            switch (playerIndex)
            {
                case 1: RumbleDurationMs_P1 = durationMs; break;
                case 2: RumbleDurationMs_P2 = durationMs; break;
                case 3: RumbleDurationMs_P3 = durationMs; break;
                case 4: RumbleDurationMs_P4 = durationMs; break;
            }
        }

        /// <summary>
        /// EN: Check if a player slot is locked (reserved for external device).
        /// FR: Vérifier si un slot joueur est verrouillé (réservé pour périphérique externe).
        /// </summary>
        public bool GetLockedSlot(int playerIndex)
        {
            switch (playerIndex)
            {
                case 1: return LockedSlot_P1;
                case 2: return LockedSlot_P2;
                case 3: return LockedSlot_P3;
                case 4: return LockedSlot_P4;
                default: return false;
            }
        }

        /// <summary>
        /// EN: Lock or unlock a player slot.
        /// FR: Verrouiller ou déverrouiller un slot joueur.
        /// </summary>
        public void SetLockedSlot(int playerIndex, bool locked)
        {
            switch (playerIndex)
            {
                case 1: LockedSlot_P1 = locked; break;
                case 2: LockedSlot_P2 = locked; break;
                case 3: LockedSlot_P3 = locked; break;
                case 4: LockedSlot_P4 = locked; break;
            }
        }

        // Gyroscope Calibration Persistence (EN/FR: Persistance calibration gyroscope)
        public WiimoteCalibration GetCalibration(string uniqueId)
        {
            if (string.IsNullOrEmpty(uniqueId)) return null;
            return SavedCalibrations.Find(c => c.UniqueId == uniqueId);
        }

        public void SetCalibration(string uniqueId, float pitch, float roll, float yaw, 
            float? accX = null, float? accY = null, float? accZ = null,
            float? nunX = null, float? nunY = null, float? nunZ = null,
            float? nunSX = null, float? nunSY = null)
        {
            if (string.IsNullOrEmpty(uniqueId)) return;

            var calib = SavedCalibrations.Find(c => c.UniqueId == uniqueId);
            if (calib == null)
            {
                calib = new WiimoteCalibration { UniqueId = uniqueId };
                SavedCalibrations.Add(calib);
            }

            calib.PitchOffset = pitch;
            calib.RollOffset = roll;
            calib.YawOffset = yaw;
            
            if (accX.HasValue) calib.AccXOffset = accX.Value;
            if (accY.HasValue) calib.AccYOffset = accY.Value;
            if (accZ.HasValue) calib.AccZOffset = accZ.Value;

            if (nunX.HasValue) calib.NunAccXOffset = nunX.Value;
            if (nunY.HasValue) calib.NunAccYOffset = nunY.Value;
            if (nunZ.HasValue) calib.NunAccZOffset = nunZ.Value;

            if (nunSX.HasValue) calib.NunStickXOffset = nunSX.Value;
            if (nunSY.HasValue) calib.NunStickYOffset = nunSY.Value;
            
            Save();
        }
        [XmlIgnore]
        public bool StartWithWindows
        {
            get => AutoStart == AutoStartMode.Windows;
            set
            {
                if (value)
                    AutoStart = AutoStartMode.Windows;
                else if (AutoStart == AutoStartMode.Windows)
                    AutoStart = AutoStartMode.None;
                
                ApplyAutoStart();
            }
        }
    }
}
