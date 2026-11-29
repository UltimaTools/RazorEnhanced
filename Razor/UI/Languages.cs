//#define LOG_CONTROL_TEXT

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Ultima;

namespace Assistant
{
    #region Localization enum

    //1044060 = Alchemy in UO cliloc
    public enum LocString : int
    {
        Null = 0,

        __Start = 1000,
        DeathStatus,
        BardMusic,
        DogSounds,
        CatSounds,
        HorseSounds,
        SheepSounds,
        SS_Sound,
        FizzleSound,
        Weather,
        DispCounters,
        RecountCounters,
        ClearAbility,
        SetPrimAb,
        SetSecAb,
        ToggleStun,
        ToggleDisarm,
        SettingAOSAb,
        AOSAbCleared,
        UndressAll,
        UndressHands,
        UndressLeft,
        UndressRight,
        UndressHat,
        UndressJewels,
        BandageSelf,
        BandageLT,
        UseBandage,
        DrinkHeal,
        DrinkCure,
        DrinkRef,
        DrinkNS,
        DrinkExp,
        DrinkStr,
        DrinkAg,
        NoBandages,
        NoItemOfType,
        DClickA1,
        ReTarget,
        Conv2DCT,
        SelTargAct,
        ProfileLoadEx,
        MacroItemOutRange,
        LiftA10,
        ConvLiftByType,
        MacroNoHold,
        EquipTo,
        DropA2,
        ConvRelLoc,
        DropRelA3,
        GumpRespB, //1050
        CloseGump,
        MenuRespA1,
        MacroNoTarg,
        AbsTarg,
        ConvLT,
        ConvTargType,
        TargRelLocA3,
        LastTarget,
        TargetSelf,
        SetLT,
        TargRandRed,
        TargRandGrey,
        TargRandBlue,
        TargRandEnemy,
        TargRandFriend,
        TargRandNFriend,
        SayQA1,
        UseSkillA1,
        CastSpellA1,
        SetAbilityA1,
        DressA1,
        UndressA1,
        UndressLayerA1,
        WaitAnyMenu,
        WaitMenuA1,
        Edit,
        WaitAnyGump,
        WaitGumpA1,
        WaitTarg,
        PauseA1,
        WaitA3,
        LoadingA1,
        StopCurrent,
        PlayA1,
        PlayingA1,
        MacroFinished,
        InitError,
        IE_1,
        IE_2,
        IE_3,
        IE_4,
        IE_5,
        IE_6, // InitError.NO_PATCH
        IE_7,
        NoMemCpy,
        SkillChanged,
        InvalidAbrev,
        InvalidIID,
        InvalidHue,
        SelItem2Count, // 1100
        ProfileCorrupt,
        NoProp,
        CounterFux,
        NoAutoCount,
        CountLow,
        SelHue,
        TakeSS,
        TitleBarTip,
        RazorStatus1,
        SetSLUp,
        SetSLDown,
        SetSLLocked,
        ConfirmDelCounter,
        ProfLoadQ,
        ProfLoadE,
        NoDelete,
        EnterProfileName,
        ProfExists,
        DressName,
        DelDressQ,
        OutOfRangeA1,
        DelDressItemQ,
        TargUndressBag,
        UB_Set,
        ItemNotFound,
        KeyUsed,
        SaveOK,
        PacketLogWarn,
        Conv2Type,
        NewMacro,
        InvalidChars,
        MacroExists,
        MacroConfRec,
        DelConf,
        InsWait,
        InsLT,
        MoveUp,
        MoveDown,
        RemAct,
        BeginRec,
        FileNotFoundA1,
        Confirm,
        FileDelError,
        NextRestart,
        PWWarn,
        NeedPort,
        QueueIgnore,
        ActQueued,
        QueueFinished,
        UseOnceAgent, // 1150
        AddTarg,
        AddContTarg,
        RemoveTarg,
        ClearList,
        TargItemAdd,
        TargCont,
        TargItemRem,
        ItemAdded,
        ItemRemoved,
        ItemsAdded,
        UseOnceEmpty,
        UseOnceStatus,
        UseOnceError,
        SellTotals,
        Remove,
        ContSet,
        Clear,
        PushDisable,
        PushEnable,
        SetHB,
        ClearHB,
        OrganizerAgent,
        Organizer,
        OrganizeNow,
        ContNotSet,
        NoBackpack,
        OrgQueued,
        OrgNoItems,
        ItemExists,
        AutoSearchEx,
        BuyTotals,
        BuyLowGold,
        EnterAmount,
        PrioSet,
        CurTime,
        CurLoc,
        UndressBagRange,
        UndressQueued,
        DressQueued,
        AlreadyDressed,
        ItemsNotFound,
        NoSpells,
        StealthSteps,
        StealthStart,
        ClearTargQueue,
        AttackLastComb,
        TQCleared,
        TargSetLT,
        LTSet,
        NewTargSet, // 1200
        TargNoOne,
        QueuedTS,
        QueuedLT,
        OTTCancel,
        TargByType,
        Scavenger,
        DeleteConfirm,
        SelSSFolder,
        HotKeys,

        // 1210 - 1248 reserved for hotkey categories
        HKSubOffset = 1249,
        // 1252 - 1300 reserved for hotkey sub-categories

        Sell = 1301,
        Buy,
        InputReq,
        CommandList,
        UseHand,
        MustDisarm,
        ArmDisarmRight,
        ArmDisarmLeft,
        DropCur,
        SpellWeaving,
        ToggleHKEnable,
        HKEnabledPress,
        HKDisabledPress,
        HKEnabled,
        HKDisabled,
        WalkA1,
        AddTargType,
        LTOutOfRange,
        SellAmount,
        SnoopFilter,
        PackSound,
        InsIF,
        InsELSE,
        InsENDIF,
        SetAmt,
        Restock,
        RestockNow,
        RestockAgent,
        RestockTarget,
        InvalidCont,
        RestockDone,
        CancelTarget,
        NewerVersion,
        Reload,
        Save,
        LTGround,
        Resync,
        DismountBlocked,
        RecStart,
        VidStop,
        RecError,
        WrongVer,
        VideoCorrupt,
        ReadError,
        CatName,
        CantDelDir,
        CanCreateDir,
        CantMoveMacro,
        Friends,

        // 1350 to 1359 reserved for PacketPlayer stop messages
        Reserved0 = 1350,
        Reserved1 = 1359,

        TargFriendAdd,
        TargFriendRem,
        FriendAdded,
        FriendRemoved,
        Constructs,
        InsFOR,
        InsENDFOR,
        NumIter,
        ClearScavCache,
        LastSpell,
        LastSkill,
        LastObj,
        AllNames,
        UseOnce,
        TargRandEnemyHuman,
        TargRandGreyHuman,
        TargRandInnocentHuman,
        TargRandCriminalHuman,
        TargRandCriminal,
        ForceEndHolding,
        RestartClient,
        ApplyOptionsRequired,
        LiftQueued,
        RestockQueued,
        StrChanged,
        DexChanged,
        IntChanged,
        LightFilter,
        HealPoisonBlocked,
        ClearDragDropQueue,
        StopNow,
        HealOrCureSelf,
        NextTarget,
        SetRestockHB,
        AddUseOnce,
        AttackLastTarg,
        EditTimeout,
        NoHold,
        NotAllowed,
        Allowed,

        // 1400 to 1465 reserved for negotiation features
        NegotiateTitle = 1400,
        AllFeaturesEnabled,
        FeatureDescBase,

        NextCliloc = 1466,
        FeatureDisabled = NextCliloc,
        FeatureDisabledText,
        InsComment,
        AddFriend,
        RemoveFriend,
        MiniHealOrCureSelf,
        NoPatchWarning,
        Dismount,
        ToggleMap,
        TooFar,
        DragDropQueueFull,
        ToggleWarPeace,
        VetRewardGump,
        ForceSizeBad,
        ScavengerHB,
        RestockHBA1,
        UseOnceHBA1,
        SellHB,
        OrganizerHBA1,
        BadServerAddr,
        PartyAccept,
        PartyDecline,
        HarmfulTarget,
        BeneficialTarget,
        RazorFriend,
        PlayFromHere,
        Initializing,
        LoadingLastProfile,
        LoadingClient,
        WaitingForClient,
        RememberDonate,
        Welcome,
        Auto2D,
        Auto3D,
        AutoDetect, // 1500
        OpacityA1,
        NewTimeout,
        NotAssigned,
        ChangeTimeout,
        EnterAName,
        Invalid,
        StaffOnlyItems,
        sStatsA1,
        DrinkApple,

        TargCloseRed,
        TargCloseGrey,
        TargCloseBlue,
        TargCloseEnemy,
        TargCloseFriend,
        TargCloseNFriend,
        TargCloseEnemyHuman,
        TargCloseGreyHuman,
        TargCloseInnocentHuman,
        TargCloseCriminalHuman,
        TargCloseCriminal,

        ProfileInUse,
        WaitingTimeout,
        NoCliLocMsg,
        NoCliLoc,
        BOD,
        LaunchBODAgent,
        NextTargetHumanoid,

        Mysticism = 1600,
        EnhancedMacroError = 1601,
        StaffOnlyNpcs,

        NewClipboardMacro = 1950,
        CopyClipboardMacro = 1951,
        DeerSounds,
        MacroRename,
        NewMacroVariable,

        TargCloseGreyMonster,
        TargCloseEnemyMonster,
        TargRandGreyMonster,
        TargRandEnemyMonster,
        CyclopTitanSounds,
        NextTargetEnemyHumanoid,
        UnableToOpenMacro,
        PauseCurrent,
        MacroPaused,
        MacroResuming,
        StunReady,
        StunSuccessful,
        StunDisabled,
        StunFailed,
        AllCorpses,
        AllMobiles,
        BullSounds,
        DragonSounds,
        SetSellAgentHotBag,
        AddUseOnceContainer,
        ChickenSounds,
        Reserved3,
        ScavengerEnableDisable,
        ScavengerSetHotBag,
        ScavengerAddTarget,
        GoldPerHotkey,
        EnterNewText,
        ImportFromPrevious,
        SetOrganizerHB,
        SetContainerLabel,
        AddToIgnore,
        RemoveFromIgnore,
        RazorIgnored,
        IgnoreAgent,
        PrevTarget,
        PrevTargetEnemyHumanoid,
        PrevTargetHumanoid,
        UseLastGumpResponse,
        SetContainerAlias,
        Interrupt,
        CaptureBod,
        DamageTracker,
        EnableHotkeys,
        DisableHotkeys,
        ClientDataMismatch,
        TargetRandom,
        TargCloseRedMonster,
        TargCloseRedHumanoid,
        TargClosest,
        TargRandomRedHuman,
        TargRandomRedMonster,
        TargRandomNFriendlyHuman,
        TargRandomNFriendlyMonster,
        TargRandomFriendlyHuman,
        TargRandomFriendlyMonster,
        TargRandomInnocentMonster,
        TargRandomCriminalMonster,
        TargClosestNFriendlyHuman,
        TargClosestNFriendlyMonster,
        TargClosestFriendlyHuman,
        TargClosestFriendlyMonster,
        TargClosestInnocentMonster,
        TargClosestCriminalMonster,
        NextTargetMonster,
        PrevTargetMonster,
        AddAllMobileFriends,
        AllCome,
        AllFollowMe,
        AllFollow,
        AllGuardMe,
        AllGuard,
        AllKill,
        AllStay,
        AllStop,
        PetCommands,
        Friend,
        StrChangeOverhead,
        DexChangeOverhead,
        IntChangeOverhead,
        SkillChangeOverhead,
        GrabItem,
        SetGrabItemHotBag,
        GrabItemTarget,
        GrabHB,
        NextTargetCriminalHumanoid,
        NextTargetMurdererHumanoid,
        NextTargetInnocentHumanoid,
        PrevTargetCriminalHumanoid,
        PrevTargetMurdererHumanoid,
        PrevTargetInnocentHumanoid,
        CriminalTargets,
        EnemyTargets,
        FriendlyTargets,
        GreyTargets,
        InnocentTargets,
        MurdererTargets,
        NonFriendlyTargets,
        NextTargetFriendlyHumanoid,
        NextTargetGreyHumanoid,
        NextTargetNonFriendlyHumanoid,
        PrevTargetFriendlyHumanoid,
        PrevTargetGreyHumanoid,
        PrevTargetNonFriendlyHumanoid,
        ToggleWar,
        TogglePeace,
        GHealOrCureSelf,
        SetLastBeneficial,
        SetLastHarmful,
        SetLTBene,
        SetLTHarm,
        TargClosestFriend,
        TargRandomFriend,
        NextTargetFriend,
        PrevTargetFriend,
        UseRightHand,
        UseLeftHand,
        InsertOverheadMessage,
        InsertWaitForTarget,
        AddAllHumanoidsAsFriends,
        NextTargetEnemyMonster,
        NextTargetCriminalMonster,
        NextTargetMurdererMonster,
        NextTargetInnocentMonster,
        PrevTargetCriminalMonster,
        PrevTargetMurdererMonster,
        PrevTargetInnocentMonster,
        NextTargetFriendlyMonster,
        NextTargetGreyMonster,
        NextTargetNonFriendlyMonster,
        PrevTargetEnemyMonster,
        PrevTargetFriendlyMonster,
        PrevTargetGreyMonster,
        PrevTargetNonFriendlyMonster,
        NewBeneficialTarget,
        NewHarmfulTarget,
        BirdSounds,
        AddAllMobilesTargetFilter,
        AddAllMobilesHumanoidTargetFilter,
        Season,
        Circle_9_Spells = 2100,
        Druid_Spells = 2120,
        Cleric_Spells = 2140,
        Last_Cleric_Spell = 2151,
        __End
    }

    #endregion

    public class Language
    {
        private static readonly Hashtable m_Controls;
        private static readonly Hashtable m_Strings;
        private static Ultima.StringList m_CliLoc = null;
        private static bool m_Loaded = false;
        private static string m_Current;
        private static string m_CliLocName = "enu";
        private static bool m_WarningShown = false;

        public static bool Loaded
        {
            get { return m_Loaded; }
        }

        public static string Current
        {
            get { return m_Current; }
        }

        public static string CliLocName
        {
            get { return m_CliLocName; }
        }

        public static Ultima.StringList CliLoc
        {
            get { return m_CliLoc; }
        }


        public static string GetControlText(string name)
        {
            name = String.Format("{0}::Text", name);
            if (m_Controls.ContainsKey(name))
                return m_Controls[name] as string;
            else
                return null;
        }

        static Language()
        {
            m_Controls = new Hashtable(32, 1.0f, StringComparer.OrdinalIgnoreCase);
            m_Strings = new Hashtable(LocString.__End - LocString.__Start + 1, 1.0f);
        }

        public static string GetString(LocString key)
        {
            string value = m_Strings[key] as string;
            if (value == null)
                value = String.Format("LanguageString \"{0}\" not found!",
                    key); //throw new MissingFieldException( String.Format( "Razor requested Language Pack string '{0}', but it does not exist in the current language pack.", key ) );
            return value;
        }

        public static string GetString(int key)
        {
            string value = null;
            if (key > (uint)LocString.__Start && key < (uint)LocString.__End)
                value = m_Strings[(LocString)key] as string;
            else if (m_CliLoc != null)
                value = m_CliLoc.GetString(key);

            if (value == null)
                value = String.Format("LanguageString \"{0}\" not found!", key);
            return value;
        }

        public static string Format(int key, params object[] args)
        {
            return String.Format(GetString(key), args);
        }

        public static string Format(LocString key, params object[] args)
        {
            return String.Format(GetString(key), args);
        }

        //public static string Skill2Str(SkillName sk)
        //{
        //    return Skill2Str((int) sk);
        //}

        public static string Skill2Str(int skill)
        {

            string value = null;
            if (m_CliLoc != null)
            {
                value = m_CliLoc.GetString(1044060 + skill);
                if (value != null && value == "")  // "" is same as null in that the skill doesnt exist
                    value = null;
            }
            if (value == null)
            {
                var ultimaSkill = Ultima.Skills.GetSkill(skill);
                if (ultimaSkill != null)
                {
                    value = ultimaSkill.Name;
                }
            }
            if (value == null)
            {
                value = String.Format("LanguageString \"{0}\" not found!", 1044060 + skill);
            }
            return value;
        }

        public static bool Load(string lang)
        {
            if (m_Current != null && m_Current == lang)
            {
                Utility.Logger.Debug($"returning because m_Current={m_Current} lang={lang}");
                return true;
            }

            m_CliLocName = "enu";
            string filename = Path.Combine(Assistant.Engine.RootPath,
                "Language", String.Format("Razor_lang.{0}", lang));
            Utility.Logger.Debug($"initial filename={filename}");
            try
            {
                filename = Utility.GetCaseInsensitiveFilePath(filename);
                Utility.Logger.Debug($"Case-fixed filename={filename}");
            }
            catch (Exception e)
            {
                Utility.Logger.Debug($"Exception - {e.ToString()}");
                return false;
            }

            m_Current = Path.GetExtension(filename).TrimStart('.');
            m_CliLocName = m_Current;
            ArrayList errors = new();
            Encoding encoding = Encoding.ASCII;

            using (StreamReader reader = new(filename))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim();
                    string lower = line.ToLower();

                    if (line == "" || line[0] == '#' || line[0] == ';' ||
                        (line.Length >= 2 && line[0] == '/' && line[1] == '/'))
                        continue;
                    else if (lower == "[controls]" || lower == "[strings]")
                        break;

                    if (lower.StartsWith("::encoding"))
                    {
                        try
                        {
                            int idx = lower.IndexOf('=') + 1;
                            if (idx > 0 && idx < lower.Length)
                                encoding = Encoding.GetEncoding(line.Substring(idx).Trim());
                        }
                        catch
                        {
                            encoding = null;
                        }

                        if (encoding == null)
                        {
                            RazorEnhanced.UI.RE_MessageBox.Show("Invalid Encoding",
                                "Error: The encoding specified in the language file was not valid.\r\nUsing ASCII.",
                                ok: "Yes", no: null, cancel: null, backColor: null);
                            encoding = Encoding.ASCII;
                        }

                        break;
                    }
                }
            }

            using (StreamReader reader = new(filename, encoding))
            {
                //m_Dict.Clear(); // just overwrite the old lang, rather than erasing it (this way if this lang is missing something, it'll appear in the old one
                int lineNum = 0;
                string line;
                bool controls = true;
                int idx = 0;

                while ((line = reader.ReadLine()) != null)
                {
                    try
                    {
                        line = line.Trim();
                        lineNum++;
                        if (line == "" || line[0] == '#' || line[0] == ';' ||
                            (line.Length >= 2 && line[0] == '/' && line[1] == '/'))
                            continue;
                        string lower = line.ToLower();
                        if (lower == "[controls]")
                        {
                            controls = true;
                            continue;
                        }
                        else if (lower == "[strings]")
                        {
                            controls = false;
                            continue;
                        }
                        else if (lower.StartsWith("::cliloc"))
                        {
                            idx = lower.IndexOf('=') + 1;
                            if (idx > 0 && idx < lower.Length)
                                m_CliLocName = lower.Substring(idx).Trim().ToUpper();
                            continue;
                        }
                        else if (lower.StartsWith("::encoding"))
                        {
                            continue;
                        }

                        idx = line.IndexOf('=');
                        if (idx < 0)
                        {
                            errors.Add(lineNum);
                            continue;
                        }

                        string key = line.Substring(0, idx).Trim();
                        string value = line.Substring(idx + 1).Trim().Replace("\\n", "\n");

                        if (controls)
                            m_Controls[key] = value;
                        else
                            m_Strings[(LocString)Convert.ToInt32(key)] = value;
                    }
                    catch
                    {
                        errors.Add(lineNum);
                    }
                } //while
            } //using

            if (errors.Count > 0)
            {
                StringBuilder sb = new();

                sb.AppendFormat("Razor enountered errors on the following lines while loading the file '{0}'\r\n",
                    filename);
                for (int i = 0; i < errors.Count; i++)
                    sb.AppendFormat("Line {0}\r\n", errors[i]);
                RazorEnhanced.UI.RE_MessageBox.Show("ERROR!",
                    "Language Pack Load Errors \r\n" + sb.ToString(),
                    ok: "Yes", no: null, cancel: null, backColor: null);
            }

            LoadCliLoc();

            m_Loaded = true;
            return true;
        }

        public static bool IsCompressedCli()
        {
            string filePath = Ultima.Files.GetFilePath(String.Format("cliloc.{0}", m_CliLocName));
            if (filePath == null)
                throw new FileNotFoundException($"Cliloc '{m_CliLocName}' is missing or has ambiguous casing in '{Ultima.Files.RootDir}'.");
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length < 4)
                    return false; // Or throw, depending on your use case

                stream.Position = 3;
                int value = stream.ReadByte();
                return value == 0x8E;
            }
        }

        public static void LoadCliLoc()
        {
            if (m_CliLocName == null || m_CliLocName.Length <= 0)
                m_CliLocName = "enu";

            try
            {
                Utility.Logger.Info($"Attempting to load cliloc from {m_CliLocName}");

                m_CliLoc = new Ultima.StringList(m_CliLocName, IsCompressedCli());
                Utility.Logger.Info($"Success load cliloc with {m_CliLoc.Entries.Count} entries");
            }
            catch (FileNotFoundException ex)
            {
                Utility.Logger.Error(ex.Message);
                RazorEnhanced.UI.RE_MessageBox.Show("CLILOC Error", ex.Message,
                    ok: "Ok", no: null, cancel: null, backColor: null);
            }
            catch (Exception)
            {
                Utility.Logger.Debug($"load failed");
                try
                {
                    string filePath = Ultima.Files.GetFilePath(String.Format("cliloc.{0}", m_CliLocName));
                    Utility.Logger.Debug($"The cliloc could not be loaded from {filePath}");
                    // Temp hack because OSI cliloc file format changed
                    filePath = filePath + ".old";
                    Ultima.Files.SetMulPath(filePath, ("cliloc." + m_CliLocName).ToLower());
                    Utility.Logger.Info($"RE-Trying to load cliloc from {m_CliLocName} after setting filename to {filePath}");
                    m_CliLoc = new Ultima.StringList(m_CliLocName, IsCompressedCli());
                    Utility.Logger.Info($"Success load cliloc with {m_CliLoc.Entries.Count} entries");
                }
                catch
                {
                    string filePath = Ultima.Files.GetFilePath(String.Format("cliloc.{0}", m_CliLocName));
                    RazorEnhanced.UI.RE_MessageBox.Show("CLILOC Error",
                        $"There was an exception while attempting to load:\r\n{filePath}",
                        ok: "Ok", no: null, cancel: null, backColor: null);

                }
            }

            if (!m_WarningShown)
            {
                if (m_CliLoc == null || m_CliLoc.Entries == null || m_CliLoc.Entries.Count < 10)
                {
                    DialogResult temp = RazorEnhanced.UI.RE_MessageBox.Show("CLILOC Error",
                        Language.GetString(LocString.NoCliLocMsg),
                        link: "https://discordapp.com/channels/292282788311203841/1269870329895977063",
                        ok: "Ok", no: null, cancel: null, backColor: null);
                }
                m_WarningShown = true;
            }
        }

        public static string GetCliloc(int num)
        {
            if (m_CliLoc == null)
                return String.Empty;

            StringEntry se = m_CliLoc.GetEntry(num);

            if (se != null)
                return se.Format();
            else
                return string.Empty;
        }

        public static string ClilocFormat(int num, string argstr)
        {
            if (m_CliLoc == null)
                return String.Empty;

            StringEntry se = m_CliLoc.GetEntry(num);

            if (se != null)
                return se.SplitFormat(argstr);
            else
                return string.Empty;
        }

        public static string ClilocFormat(int num, params object[] args)
        {
            if (m_CliLoc == null)
                return String.Empty;

            StringEntry se = m_CliLoc.GetEntry(num);

            if (se != null)
                return se.Format(args);
            else
                return string.Empty;
        }

        private static void LoadControls(string name, System.Windows.Forms.Control.ControlCollection controls)
        {
            if (controls == null)
                return;

            for (int i = 0; i < controls.Count; i++)
            {
                string find = String.Format("{0}::{1}", name, controls[i].Name);
                string str = m_Controls[find] as string;
                if (str != null)
                    controls[i].Text = str;

                if (controls[i] is ListView)
                {
                    foreach (ColumnHeader ch in ((ListView)controls[i]).Columns)
                    {
                        find = String.Format("{0}::{1}::{2}", name, controls[i].Name, ch.Index);
                        str = m_Controls[find] as string;
                        if (str != null)
                            ch.Text = str;
                    }
                }

                LoadControls(name, controls[i].Controls);
            }
        }

        public static void LoadControlNames(System.Windows.Forms.Form form)
        {
#if LOG_CONTROL_TEXT
            DumpControls( form );
#endif

            LoadControls(form.Name, form.Controls);
            string text = m_Controls[String.Format("{0}::Text", form.Name)] as string;
            if (text != null)
                form.Text = text;

            if (form is MainForm)
                ((MainForm)form).UpdateTitle();
        }
        internal static string ParsePropsCliloc(string instring)
        {
            // Some of the free servers are putting html attributes in, so just rip them out for our purposes
            // for non-html I tested and it does nothing
            if (instring.Length == 0)
                return "";
            HtmlAgilityPack.HtmlDocument doc = new();
            doc.LoadHtml(instring);
            StringBuilder sb = new();
            foreach (HtmlAgilityPack.HtmlTextNode node in doc.DocumentNode.SelectNodes("//text()"))
            {
                sb.Append(node.Text);
            }
            string propString = sb.ToString();

            bool subprops = false;
            int i = 0;

            if (propString.Length > 7)
                subprops = true;

            string number = string.Empty;

            foreach (char str in propString)
            {
                if (subprops)
                {
                    if (i > 7)
                        if (char.IsDigit(str) || str == '-' || str == '.')
                            number += str.ToString();
                }
                else
                {
                    if (char.IsDigit(str) || str == '-' || str == '.')
                    {
                        number += str.ToString();
                    }
                    else
                        break;
                }

                i++;
            }
            return number;
        }
        internal static string ParseSubCliloc(string arg)
        {
            if (arg == null)
                return null;

            string result = "";

            List<string> elements = arg.Split('\t').ToList<string>();
            foreach (string element in elements)
            {
                if (element.Length > 1 && element[0] == '#')
                {
                    int value = Int32.MinValue;
                    Int32.TryParse(element.Substring(1, element.Length - 1), out value);
                    if (value != Int32.MinValue)
                    {
                        Ultima.StringEntry se = m_CliLoc.GetEntry(value);
                        if (se != null && se.Text != null)
                            result += se.Text + '\t';
                        else
                            result += element + '\t';
                    }
                    else
                        result += element + '\t';
                }
                else
                    result += element + '\t';
            }

            return result[result.Length - 1] == '\t' ? result.Substring(0, result.Length - 1) : result;
        }
#if LOG_CONTROL_TEXT
        public static void DumpControls( System.Windows.Forms.Form form )
        {
            using ( StreamWriter w = new StreamWriter( form.Name+".controls.txt" ) )
            {
                w.WriteLine( "{0}::Text={1}", form.Name, form.Text );
                Dump( form.Name, form.Controls, w );
            }
        }

        private static void Dump( string name, System.Windows.Forms.Control.ControlCollection ctrls, StreamWriter w )
        {
            for(int i = 0;ctrls != null && i<ctrls.Count;i++)
            {
                if ( !(ctrls[i] is System.Windows.Forms.TextBox) && !(ctrls[i] is System.Windows.Forms.ComboBox) )
                {
                    if ( ctrls[i].Text.Length > 0 )
                        w.WriteLine( "{0}::{1}={2}", name, ctrls[i].Name, ctrls[i].Text );
                    if ( ctrls[i] is ListView )
                    {
                        foreach ( ColumnHeader ch in ((ListView)ctrls[i]).Columns )
                            w.WriteLine( "{0}::{1}::{2}={3}", name, ctrls[i].Name, ch.Index, ch.Text );
                    }
                }

                Dump( name, ctrls[i].Controls, w );
            }
        }
#endif
    }
}
