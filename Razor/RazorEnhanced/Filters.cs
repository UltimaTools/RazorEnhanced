using Assistant;
using Assistant.UI;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows.Forms;


namespace RazorEnhanced
{
    public class Filters
    {
        /////////////////// START - STATIC FIELD ///////////////////////
        const ushort WallStaticID = 0x28A8;
        //const ushort WallStaticIDStone = 0x0750;
        const ushort WallStaticIDStone = 0x1363;

        internal enum WallColor : ushort
        {
            Stone = 0x3B1,
            Fire = 0x0845,
            Poison = 0x016A,
            Paralyze = 0x00DA,
            Energy = 0x0125
        }
        internal static bool MakeWallStatic(Assistant.Item wall)
        {
            switch (wall.TypeID.Value)
            {
                case 0x0080:
                case 0x0082:
                    wall.TypeID = WallStaticIDStone;
                    wall.Hue = (ushort)WallColor.Stone;
                    Assistant.Client.Instance.SendToClient(new WorldItem(wall));
                    if (Engine.MainWindow.ShowMessageFieldCheckBox.Checked)
                        Assistant.Client.Instance.SendToClient(new UnicodeMessage(wall.Serial, wall.TypeID, MessageType.Regular, (ushort)WallColor.Stone, 3,
                            Language.CliLocName, wall.Name, "[Wall Of Stone]"));
                    return true;
                case 0x3996:
                case 0x398C:
                    wall.TypeID = WallStaticID;
                    wall.Hue = (ushort)WallColor.Fire;
                    Assistant.Client.Instance.SendToClient(new WorldItem(wall));
                    if (Engine.MainWindow.ShowMessageFieldCheckBox.Checked)
                        Assistant.Client.Instance.SendToClient(new UnicodeMessage(wall.Serial, wall.TypeID, MessageType.Regular, (ushort)WallColor.Fire, 3, Language.CliLocName, wall.Name, "[Fire Field]"));
                    return true;
                case 0x3915:
                case 0x3920:
                case 0x3922:
                    wall.TypeID = WallStaticID;
                    wall.Hue = (ushort)WallColor.Poison;
                    Assistant.Client.Instance.SendToClient(new WorldItem(wall));
                    if (Engine.MainWindow.ShowMessageFieldCheckBox.Checked)
                        Assistant.Client.Instance.SendToClient(new UnicodeMessage(wall.Serial, wall.TypeID, MessageType.Regular, (ushort)WallColor.Poison, 3, Language.CliLocName, wall.Name, "[Poison Field]"));
                    return true;
                case 0x3967:
                case 0x3979:
                    wall.TypeID = WallStaticID;
                    wall.Hue = (ushort)WallColor.Paralyze;
                    Assistant.Client.Instance.SendToClient(new WorldItem(wall));
                    if (Engine.MainWindow.ShowMessageFieldCheckBox.Checked)
                        Assistant.Client.Instance.SendToClient(new UnicodeMessage(wall.Serial, wall.TypeID, MessageType.Regular, (ushort)WallColor.Paralyze, 3, Language.CliLocName, wall.Name, "[Paralyze Field]"));
                    return true;
                case 0x3946:
                case 0x3956:
                    wall.TypeID = WallStaticID;
                    wall.Hue = (ushort)WallColor.Energy;
                    Assistant.Client.Instance.SendToClient(new WorldItem(wall));
                    if (Engine.MainWindow.ShowMessageFieldCheckBox.Checked)
                        Assistant.Client.Instance.SendToClient(new UnicodeMessage(wall.Serial, wall.TypeID, MessageType.Regular, (ushort)WallColor.Energy, 3, Language.CliLocName, wall.Name, "[Energy Field]"));
                    return true;
                default:
                    return false;
            }
        }
        /////////////////// END - STATIC FIELD /////////////////////////


        /////////////////// START - FLAG HIGHLIGHT /////////////////////
        internal static void ProcessMessage(Assistant.Mobile m)
        {
            if (m.Serial == World.Player.Serial)      // Skip Self
                return;

            if (Engine.MainWindow.FlagsHighlightCheckBox.Checked)
            {
                if (m.Poisoned)
                    Mobiles.Message(m.Serial, 10, "[Poisoned]", false);
                if (m.IsGhost)
                {
                    if (m.PropsUpdated)
                        Mobiles.Message(m.Serial, 10, "[Dead]", false);
                }
                if (m.Paralized)
                    Mobiles.Message(m.Serial, 10, "[Paralized]", false);
                if (m.Blessed)
                    Mobiles.Message(m.Serial, 10, "[Mortalled]", false);
            }

            /*  if (Engine.MainWindow.HighlightTargetCheckBox.Checked)
                {
                    if (Targeting.IsLastTarget(m))
                        Mobiles.Message(m.Serial, 10, "*[Target]*", false);
                }*/
        }
        //////////////////// END - FLAG HIGHLIGHT //////////////////////


        /////////////////// START - GRAPH FILTER ///////////////////////
        [Serializable]
        public class GraphChangeData
        {
            private readonly bool m_Selected;
            [JsonProperty("Selected")]
            public bool Selected { get { return m_Selected; } }

            private readonly int m_GraphReal;
            public int GraphReal { get { return m_GraphReal; } }

            private readonly int m_GraphNew;
            public int GraphNew { get { return m_GraphNew; } }

            private readonly int m_ColorNew;
            public int ColorNew { get { return m_ColorNew; } }

            public GraphChangeData(bool selected, int graphreal, int graphnew, int colornew)
            {
                m_Selected = selected;
                m_GraphReal = graphreal;
                m_GraphNew = graphnew;
                m_ColorNew = colornew;
            }
        }

        internal static void CopyJournalFilterTable()
        {
            Settings.JournalFilter.ClearList();

            foreach (DataGridViewRow gridRow in Assistant.Engine.MainWindow.JournalFilterDataGrid.Rows)
            {
                if (gridRow.IsNewRow)
                    continue;
                Settings.JournalFilter.Insert(gridRow.Cells[0].Value.ToString());
            }
            Settings.Save();

        }

        internal static void CopyGraphTable()
        {
            Settings.GraphFilter.ClearList(); // Rimuove vecchi dati dal save

            foreach (DataGridViewRow row in Assistant.Engine.MainWindow.GraphFilterDataGrid.Rows)
            {
                if (row.IsNewRow)
                    continue;

                bool.TryParse(row.Cells[0].Value.ToString(), out bool check);


                int color;
                if ((string)row.Cells[3].Value == "No Change")
                    color = -1;
                else
                    color = Convert.ToInt32((string)row.Cells[3].Value, 16);


                Settings.GraphFilter.Insert(check, Convert.ToInt32((string)row.Cells[1].Value, 16), Convert.ToInt32((string)row.Cells[2].Value, 16), color);
            }

            Settings.Save(); // Salvo dati
        }

        internal static void InitJournalFilterGrid()
        {
            Assistant.Engine.MainWindow.JournalFilterDataGrid.Rows.Clear();
            foreach (string text in RazorEnhanced.Settings.JournalFilter.ReadAll())
            {
                Assistant.Engine.MainWindow.JournalFilterDataGrid.Rows.Add(new object[] { text });
            }
        }

        internal static void InitGraphGrid()
        {
            ReloadGraphFilterData();
            Assistant.Engine.MainWindow.GraphFilterDataGrid.Rows.Clear();
            foreach (GraphChangeData item in m_graphfilterdata)
            {
                string color = "No Change";
                if (item.ColorNew != -1)
                    color = "0x" + item.ColorNew.ToString("X4");

                Assistant.Engine.MainWindow.GraphFilterDataGrid.Rows.Add(new object[] { item.Selected.ToString(), "0x" + item.GraphReal.ToString("X4"), "0x" + item.GraphNew.ToString("X4"), color });
            }
        }

        private static List<GraphChangeData> m_graphfilterdata = new();
        internal static void ReloadGraphFilterData()
        {
            m_graphfilterdata = Settings.GraphFilter.ReadAll();
        }

        internal static Packet GraphChangeBody(Packet p, ushort body, out bool block, out bool newcolor, out int color)
        {
            block = newcolor = false;
            color = 0;
            foreach (GraphChangeData graphdata in m_graphfilterdata)
            {
                if (!graphdata.Selected)
                    continue;
                if (body != graphdata.GraphReal)
                    continue;

                if (graphdata.GraphNew == 0)
                {
                    block = true;
                    break;
                }

                p.Seek(-2, SeekOrigin.Current);
                p.Write((ushort)(graphdata.GraphNew));

                if (graphdata.ColorNew != -1) // -1 no change
                {
                    newcolor = true;
                    color = graphdata.ColorNew;
                }
                break;
            }
            return p;
        }
        /////////////////// END - GRAPH FILTER /////////////////////////


        ///////////////////// START - AUTOCARVER ///////////////////////
        private static readonly Queue<int> m_IgnoreCutCorpiQueue = new();
        private static bool m_AutoCarver;
        private static int m_carverblade;

        internal static int AutoCarverBlade
        {
            get { return m_carverblade; }

            set
            {
                m_carverblade = value;
                Engine.MainWindow.SafeAction(s => s.AutoCarverBladeLabel.Text = "0x" + value.ToString("X8"));
            }
        }

        internal static bool AutoCarver
        {
            get { return m_AutoCarver; }
            set { m_AutoCarver = value; }
        }

        internal static void AutoCarverEngine(Items.Filter filter)
        {
            if (!Client.Running)
                return;

            if (World.Player == null)       // Esce se non loggato
                return;

            if (m_carverblade == 0)       // Esce in caso di errore lettura blade
                return;

            List<Item> corpi = Items.ApplyFilter(filter);

            foreach (Item corpo in corpi)
            {
                if (!m_IgnoreCutCorpiQueue.Contains(corpo.Serial))
                {
                    DragDropManager.CorpseToCutSerial.Enqueue(corpo.Serial);
                    m_IgnoreCutCorpiQueue.Enqueue(corpo.Serial);
                }
            }
        }

        private static readonly Items.Filter m_corpsefilter = new()
        {
            RangeMax = 3,
            Movable = -1,
            Multi = -1,
            IsCorpse = 1,
            IsDoor = -1,
            OnGround = 1,
            Enabled = true
        };

        internal static void CarveAutoRun()
        {
            AutoCarverEngine(m_corpsefilter);
        }
        /////////////////////// END - AUTOCARVER ///////////////////////


        ///////////////////// START - BONE CUTTER //////////////////////
        private static bool m_BoneCutter;
        private static int m_bonecutterblade;

        internal static int BoneCutterBlade
        {
            get { return m_bonecutterblade; }

            set
            {
                m_bonecutterblade = value;
                Engine.MainWindow.SafeAction(s => s.BoneBladeLabel.Text = "0x" + value.ToString("X8"));
            }
        }

        internal static bool BoneCutter
        {
            get { return m_BoneCutter; }
            set { m_BoneCutter = value; }
        }

        internal static void BoneCutterEngine(Items.Filter filter)
        {
            if (!Client.Running)
                return;

            if (World.Player == null)       // Esce se non loggato
                return;

            if (m_bonecutterblade == 0)       // Esce in caso di errore lettura blade
                return;

            List<Item> bones = Items.ApplyFilter(filter);

            foreach (Item bone in bones)
            {
                Target.Cancel();
                if (Items.FindBySerial(BoneCutterBlade) != null)
                {
                    Items.UseItem(Items.FindBySerial(BoneCutterBlade));
                    Target.WaitForTarget(1000, true);
                    Target.TargetExecute(bone.Serial);
                    Thread.Sleep(Settings.General.ReadInt("ObjectDelay"));
                }
            }
        }

        private static readonly Items.Filter m_bonefilter = new()
        {
            Graphics = new List<int> { 0x0ECA, 0x0ECB, 0x0ECC, 0x0ECD, 0x0ECE, 0x0ECF, 0x0ED0, 0x0ED1, 0x0ED2 },
            RangeMax = 1,
            Movable = -1,
            Multi = -1,
            IsCorpse = -1,
            IsDoor = -1,
            OnGround = 1,
            Enabled = true
        };

        internal static void BoneCutterRun()
        {
            if (Assistant.Client.Instance.ServerEncrypted)
                m_bonefilter.Movable = -1;

            BoneCutterEngine(m_bonefilter);
        }
        /////////////////////// END - BONE CUTTER //////////////////////


        ///////////////////// START - AUTO REMOUNT /////////////////////
        private static bool m_AutoModeRemount;
        private static int m_autoremountdelay;
        private static int m_autoremountedelay;
        private static int m_autoremountserial;

        // The mount serial is persisted between sessions and is not guaranteed to
        // name something the player can use: a pet left in a house, an ethereal
        // locked down in a bag, one in a bank box, or a serial the shard has since
        // handed to a different object.  The server refuses those — a pet must be
        // adjacent, an ethereal must be on your person — and a client that asks
        // again once a second, forever, looks exactly like packet hacking: that is
        // a ban, not a bug report.  So the agent only asks when the server can
        // accept it, and backs off when a request is ignored instead of hammering
        // the serial.

        // A pet mount must be less than 2 tiles away (2 tiles is refused in every
        // direction), so adjacency is the only distance worth asking from.
        // Chebyshev (Utility.Distance), because UO's in-range test is a square: a
        // diagonal neighbour counts as 1 tile.
        private const int RemountReachTiles = 1;
        private const int RemountPollMs = 250;
        private const int RemountBackoffIncrementMs = 1000;
        private const int RemountMaxBackoffMs = 8000;
        private const int RemountErrorPauseMs = 1000;

        private static DateTime m_nextAllowedRemountTime = DateTime.MinValue;
        private static int m_consecutiveRemountRefusals;
        private static int m_loggedUnreachableSerial;

        internal static int AutoRemountDelay
        {
            get { return m_autoremountdelay; }

            set
            {
                m_autoremountdelay = value;
                Engine.MainWindow.SafeAction(s => s.RemountDelay.Text = value.ToString());
            }
        }

        public static int AutoRemountEDelay
        {
            get { return m_autoremountedelay; }

            set
            {
                m_autoremountedelay = value;
                Engine.MainWindow.SafeAction(s => s.RemountEDelay.Text = value.ToString());
            }
        }

        public static int AutoRemountSerial
        {
            get { return m_autoremountserial; }

            set
            {
                m_autoremountserial = value;
                Engine.MainWindow.SafeAction(s => s.RemountSerialLabel.Text = "0x" + value.ToString("X8"));
            }
        }

        internal static bool AutoModeRemount
        {
            get { return m_AutoModeRemount; }
            set { m_AutoModeRemount = value; }
        }

        internal static void RemountAutoRun()
        {
            while (Client.Running && m_AutoModeRemount)
            {
                try
                {
                    RemountStep();
                    Thread.Sleep(RemountPollMs);
                }
                catch (ThreadAbortException)
                {
                    // Thread.Abort() from ScriptTimer.Stop()
                    return;
                }
                catch (ThreadInterruptedException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    Utility.Logger.Debug(ex, "AutoRemount: step failed");
                    Thread.Sleep(RemountErrorPauseMs);
                }
            }
        }

        private static void RemountStep()
        {
            if (World.Player == null)
                return;

            if (m_autoremountserial == 0)
                return;

            if (World.Player.IsGhost)
                return;

            if (!World.Player.IsHuman) // Not mount if not human form
                return;

            if (World.Player.GetItemOnLayer(Layer.Mount) != null)   // Gia su mount
            {
                ClearRemountBackoff();
                return;
            }

            if (DateTime.UtcNow < m_nextAllowedRemountTime)
                return;

            Assistant.Item etheralMount = Assistant.World.FindItem(m_autoremountserial);
            if (etheralMount != null && etheralMount.Serial.IsItem)
            {
                if (!CanUseMountItem(etheralMount, out string reason))
                {
                    LogMountWait(m_autoremountserial, reason);
                    return;
                }

                Items.UseItem(m_autoremountserial);
                Thread.Sleep(m_autoremountedelay);
                TallyRemountResult(m_autoremountserial);
                return;
            }

            Assistant.Mobile mount = Assistant.World.FindMobile(m_autoremountserial);
            if (mount != null && mount.Serial.IsMobile)
            {
                if (!CanReachMount(mount.Position, m_autoremountserial))
                    return;

                Mobiles.UseMobile(m_autoremountserial);
                Thread.Sleep(m_autoremountdelay);
                TallyRemountResult(m_autoremountserial);
            }
        }

        /// <summary>
        /// True when the pet mount is on a tile the server will accept a use
        /// request from.  A pet is only usable from an adjacent tile — 2 tiles is
        /// refused in every direction — so anything further is a request the
        /// server can only reject, and a stream of rejected requests on one
        /// serial is what a shard's packet checks flag.
        /// </summary>
        private static bool CanReachMount(IPoint2D position, int serial)
        {
            if (World.Player == null)
                return false;

            int distance = Utility.Distance(World.Player.Position, position);
            if (distance <= RemountReachTiles)
            {
                if (m_loggedUnreachableSerial == serial)
                {
                    Utility.Logger.Debug("AutoRemount: 0x{0:X8} is in reach ({1} tile(s)) — mounting", serial, distance);
                    m_loggedUnreachableSerial = 0;
                }
                return true;
            }

            LogMountWait(serial, string.Format("{0} tiles away", distance));
            return false;
        }

        /// <summary>
        /// True only when the server will accept a use request for this mount
        /// item.  An ethereal must be on the player's person — in the pack, or in
        /// a bag carried in it.  Lying on the ground, or inside a bag locked down
        /// on the ground, the server answers "the ethereal must be on your
        /// person", so asking only costs a packet it must reject, and repeating
        /// that once a second is what a shard's packet checks flag.  A container
        /// known only by serial has no tile at all either — Item.GetWorldPosition()
        /// would answer with the item's own container-relative position — so only
        /// a chain that ends at the player counts.
        /// </summary>
        private static bool CanUseMountItem(Assistant.Item mount, out string reason)
        {
            reason = "it must be on your person";

            object node = mount.Container;

            for (int depth = 0; depth < 100; depth++)
            {
                if (node is Assistant.Mobile holder)
                {
                    if (holder != World.Player)
                        return false;               // someone else is carrying it

                    reason = null;                  // carried — always in reach
                    return true;
                }

                if (!(node is Assistant.Item container))
                    return false;                   // on the ground, or a serial that does not resolve

                node = container.Container;
            }

            return false;
        }

        /// <summary>
        /// Polled four times a second, so the wait is reported once per serial
        /// rather than on every pass.
        /// </summary>
        private static void LogMountWait(int serial, string reason)
        {
            if (m_loggedUnreachableSerial == serial)
                return;

            Utility.Logger.Debug("AutoRemount: 0x{0:X8} not usable yet ({1}) — waiting", serial, reason);
            m_loggedUnreachableSerial = serial;
        }

        private static void TallyRemountResult(int serial)
        {
            if (World.Player != null && World.Player.GetItemOnLayer(Layer.Mount) != null)
            {
                ClearRemountBackoff();
                return;
            }

            m_consecutiveRemountRefusals++;
            int delayMs = Math.Min(m_consecutiveRemountRefusals * RemountBackoffIncrementMs, RemountMaxBackoffMs);
            m_nextAllowedRemountTime = DateTime.UtcNow + TimeSpan.FromMilliseconds(delayMs);

            Utility.Logger.Debug("AutoRemount: 0x{0:X8} refused (refusals: {1}, next attempt in {2}ms)",
                serial, m_consecutiveRemountRefusals, delayMs);
        }

        private static void ClearRemountBackoff()
        {
            m_consecutiveRemountRefusals = 0;
            m_nextAllowedRemountTime = DateTime.MinValue;
            m_loggedUnreachableSerial = 0;   // re-arm the wait diagnostic for the next episode
        }
        /////////////////////// END - AUTO REMOUNT /////////////////////

        ///////////////////// START - Minimum Damage Displayed /////////////////////
        private static int m_MinDmgDisplay;
        internal static int MinDamageDisplayed
        {
            get
            {
                if (Engine.MainWindow.MinDmgDisplayCheckbox.Checked)
                    return m_MinDmgDisplay;
                else
                    return 0;
            }
            set
            {
                m_MinDmgDisplay = value;
                Engine.MainWindow.SafeAction(s => s.MinDamageShown.Text = value.ToString());
            }
        }
        /////////////////////// END - Minimum Damage Displayed /////////////////////


        ///////////////////// START - FLAG COLOR ///////////////////////
        internal enum HighLightColor : ushort
        {
            Poison = 0x0042,
            Paralized = 0x013C,
            Mortal = 0x002E,
            BloodOath = 0x0026
        }

        private static readonly List<Assistant.Layer> m_colorized_layer = new()
        {
            Layer.Backpack,
            Layer.Invalid,
            Layer.FirstValid,
            Layer.RightHand,
            Layer.LeftHand,
            Layer.Shoes,
            Layer.Pants,
            Layer.Shirt,
            Layer.Head,
            Layer.Neck,
            Layer.Gloves,
            Layer.InnerTorso,
            Layer.MiddleTorso,
            Layer.Arms,
            Layer.Cloak,
            Layer.OuterTorso,
            Layer.OuterLegs,
            Layer.InnerLegs,
            Layer.LastUserValid,
            Layer.Mount,
            Layer.LastValid,
            Layer.Hair
        };

        internal static void Decolorize(Assistant.Mobile m)
        {
            if (m.IsGhost) // Non eseguire azione se fantasma
                return;

            foreach (Layer l in m_colorized_layer)
            {
                Assistant.Item i = m.GetItemOnLayer(l);
                if (i == null)
                    continue;

                if (i.TypeID == 0x204E && i.Hue == 0x08FD) // Death Shround
                    i.TypeID = 0x1F03;

                Assistant.Client.Instance.SendToClient(new EquipmentItem(i, i.Hue, m.Serial));
            }
        }
        internal static void ApplyColor(Assistant.Mobile m)
        {
            if (m.IsGhost) // Non eseguire azione se fantasma
                return;

            int color;
            if (m.Poisoned)
                color = (int)HighLightColor.Poison;
            else if (m.Paralized)
                color = (int)HighLightColor.Paralized;
            else if (m.Blessed) // Mortal
                color = (int)HighLightColor.Mortal;
            else if (m == World.Player && World.Player.Buffs.ContainsKey(BuffIcon.BloodOathCurse))
                color = (int)HighLightColor.BloodOath;
            else
            {
                Decolorize(m);
                return;
            }

            // Apply color for valid flag
            foreach (Layer l in m_colorized_layer)
            {
                Assistant.Item i = m.GetItemOnLayer(l);
                if (i == null)
                    continue;

                Assistant.Client.Instance.SendToClient(new EquipmentItem(i, (ushort)color, m.Serial));
            }
        }

        internal static Packet MobileColorize(Packet p, Assistant.Mobile m)
        {
            if (m.IsGhost) // Non eseguire azione se fantasma
                return p;

            int ltHue = Engine.MainWindow.LTHilight;
            if (ltHue != 0 && Targeting.IsLastTarget(m))
                p = RewriteColorAndFlag(p, (ushort)ltHue);

            else
            {
                // Blocco Color Highlight flag
                if ((m != World.Player && Engine.MainWindow.ColorFlagsHighlightCheckBox.Checked) || (m == World.Player && Engine.MainWindow.ColorFlagsSelfHighlightCheckBox.Checked))
                {
                    if (m.Poisoned)
                        p = RewriteColorAndFlag(p, (ushort)HighLightColor.Poison);

                    else if (m.Paralized)
                        p = RewriteColorAndFlag(p, (ushort)HighLightColor.Paralized);

                    else if (m.Blessed) // Mortal
                        p = RewriteColorAndFlag(p, (ushort)HighLightColor.Mortal);
                }
            }
            return p;
        }

        internal static Packet MobileIncomingItemColorize(Packet p, Assistant.Mobile m, bool newmobincoming, Assistant.Item item = null)
        {
            int ltHue = Engine.MainWindow.LTHilight;
            if (newmobincoming)
            {
                if (ltHue != 0 && Targeting.IsLastTarget(m))
                    p = RewriteColor(p, (ushort)ltHue);
                else
                {
                    // Blocco Color Highlight flag
                    if ((m != World.Player && Engine.MainWindow.ColorFlagsHighlightCheckBox.Checked) || (m == World.Player && Engine.MainWindow.ColorFlagsSelfHighlightCheckBox.Checked))
                    {
                        if (m.Poisoned)
                            p = RewriteColor(p, (ushort)HighLightColor.Poison);

                        else if (m.Paralized)
                            p = RewriteColor(p, (ushort)HighLightColor.Paralized);

                        else if (m.Blessed) // Mortal
                            p = RewriteColor(p, (ushort)HighLightColor.Mortal);
                    }
                }
            }
            else
            {
                if (m.IsGhost) // Non eseguire azione se fantasma
                    return p;

                if (ltHue != 0 && Targeting.IsLastTarget(m))
                {
                    Assistant.Client.Instance.SendToClient(new EquipmentItem(item, (ushort)(ltHue & 16383), m.Serial));
                }
                else
                {
                    int color = 0;
                    if (m.Poisoned)
                        color = (int)HighLightColor.Poison;
                    else if (m.Paralized)
                        color = (int)HighLightColor.Paralized;
                    else if (m.Blessed) // Mortal
                        color = (int)HighLightColor.Mortal;

                    if (color != 0)
                        Assistant.Client.Instance.SendToClient(new EquipmentItem(item, (ushort)color, m.Serial));
                }
            }
            return p;
        }

        internal static Packet EquipmentUpdateColorize(Packet p, Assistant.Item i)
        {
            int ltHue = Engine.MainWindow.LTHilight;
            if (ltHue != 0 && Targeting.IsLastTarget(i.Container as Assistant.Mobile))
                p = RewriteColor(p, (ushort)ltHue);
            else
            {
                Assistant.Mobile m = (i.Container as Assistant.Mobile);
                if (m != null && !m.IsGhost)
                {
                    // Blocco Color Highlight flag
                    if (Engine.MainWindow.ColorFlagsHighlightCheckBox.Checked || Engine.MainWindow.ColorFlagsSelfHighlightCheckBox.Checked)
                    {
                        if (m.Poisoned)
                            p = RewriteColor(p, (ushort)HighLightColor.Poison);

                        else if (m.Paralized)
                            p = RewriteColor(p, (ushort)HighLightColor.Paralized);

                        else if (m.Blessed) // Mortal
                            p = RewriteColor(p, (ushort)HighLightColor.Mortal);

                        else if (m == World.Player && World.Player.Buffs.ContainsKey(BuffIcon.BloodOathCurse))
                            p = RewriteColor(p, (ushort)HighLightColor.BloodOath);
                    }
                }
            }
            return p;
        }

        private static Packet RewriteColor(Packet p, ushort color)
        {
            p.Seek(-2, SeekOrigin.Current);
            p.Write(color);
            return p;
        }
        private static Packet RewriteColorAndFlag(Packet p, ushort color)
        {
            p.Seek(-3, SeekOrigin.Current);
            p.Write((short)color);
            p.Seek(+1, SeekOrigin.Current);
            return p;
        }
        ///////////////////// END -  FLAG COLOR ////////////////////////

        ///////////////////// START - NPC ORC-LIZARD-RAT Talk filter ////////////////////////
        internal static bool IsOrcLizardRat(int body)
        {
            if (body >= 0x0021 && body <= 0x0024) // lizard
                return true;

            if (body == 0x0007 || body == 0x0029 || body == 0x0011 || (body >= 0x008a && body <= 0x008c)) // orc
                return true;

            if (body >= 0x02a && body <= 0x02f) // ratmen
                return true;

            return false;
        }

        ///////////////////// END - NPC ORC-LIZARD-RAT Talk filter //////////////////////////


        //////////////// Load settings ////////////////
        internal static void LoadSettings()
        {
            Engine.MainWindow.HighlightTargetCheckBox.Checked = Settings.General.ReadBool("HighlightTargetCheckBox");
            Engine.MainWindow.FlagsHighlightCheckBox.Checked = Settings.General.ReadBool("FlagsHighlightCheckBox");
            Engine.MainWindow.ShowStaticFieldCheckBox.Checked = Settings.General.ReadBool("ShowStaticFieldCheckBox");
            Engine.MainWindow.BlockTradeRequestCheckBox.Checked = Settings.General.ReadBool("BlockTradeRequestCheckBox");
            Engine.MainWindow.BlockPartyInviteCheckBox.Checked = Settings.General.ReadBool("BlockPartyInviteCheckBox");
            Engine.MainWindow.MobFilterCheckBox.Checked = Settings.General.ReadBool("MobFilterCheckBox");
            Engine.MainWindow.AutoCarverCheckBox.Checked = Settings.General.ReadBool("AutoCarverCheckBox");
            Engine.MainWindow.BoneCutterCheckBox.Checked = Settings.General.ReadBool("BoneCutterCheckBox");
            AutoCarverBlade = Settings.General.ReadInt("AutoCarverBladeLabel");
            BoneCutterBlade = Settings.General.ReadInt("BoneBladeLabel");
            Engine.MainWindow.RemountCheckbox.Checked = Settings.General.ReadBool("RemountCheckbox");
            Engine.MainWindow.ShowHeadTargetCheckBox.Checked = Settings.General.ReadBool("ShowHeadTargetCheckBox");
            Engine.MainWindow.BlockHealPoisonCheckBox.Checked = Settings.General.ReadBool("BlockHealPoison");
            Engine.MainWindow.BlockChivalryHealCheckBox.Checked = Settings.General.ReadBool("BlockChivalryHealCheckBox");
            Engine.MainWindow.BlockBigHealCheckBox.Checked = Settings.General.ReadBool("BlockBigHealCheckBox");
            Engine.MainWindow.BlockMiniHealCheckBox.Checked = Settings.General.ReadBool("BlockMiniHealCheckBox");
            Engine.MainWindow.ColorFlagsHighlightCheckBox.Checked = Settings.General.ReadBool("ColorFlagsHighlightCheckBox");
            Engine.MainWindow.ShowMessageFieldCheckBox.Checked = Settings.General.ReadBool("ShowMessageFieldCheckBox");
            Engine.MainWindow.ShowAgentMessageCheckBox.Checked = Settings.General.ReadBool("ShowAgentMessageCheckBox");
            Engine.MainWindow.ColorFlagsSelfHighlightCheckBox.Checked = Settings.General.ReadBool("ColorFlagsSelfHighlightCheckBox");
            AutoRemountDelay = Settings.General.ReadInt("MountDelay");
            AutoRemountEDelay = Settings.General.ReadInt("EMountDelay");
            AutoRemountSerial = Settings.General.ReadInt("MountSerial");
            MinDamageDisplayed = RazorEnhanced.Settings.General.ReadInt("LimitDamageDisplayValue");

            InitGraphGrid();
            InitJournalFilterGrid();
        }
    }
}
