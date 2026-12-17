using BaseUtils;
using EliteDangerousCore;
using ExtendedControls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace UnitTest
{
    public partial class UnitTests : Form
    {
        ThemeList theme;
        public UnitTests()
        {
            InitializeComponent();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            EDDiscovery.Icons.ForceInclusion.Include();      // Force the assembly into the project by a empty call
            BaseUtils.Icons.IconSet.CreateSingleton();
            System.Reflection.Assembly iconasm = BaseUtils.ResourceHelpers.GetAssemblyByName("EDDiscovery.Icons");
            BaseUtils.Icons.IconSet.Instance.LoadIconsFromAssembly(iconasm);
            BaseUtils.Icons.IconSet.Instance.AddAlias("settings", "Controls.Settings");             // from use by action system..
            BaseUtils.Icons.IconSet.Instance.AddAlias("missioncompleted", "Journal.MissionCompleted");
            BaseUtils.Icons.IconSet.Instance.AddAlias("speaker", "Legacy.speaker");
            BaseUtils.Icons.IconSet.Instance.AddAlias("Default", "Legacy.star");        // MUST be present

            MaterialCommodityMicroResourceType.Initialise();
            ItemData.Initialise();
            Stars.Prepopulate();                                // we do it this way instead of statically because we don't want them autofilled
            Planets.Prepopulate();
            EngineeringRecipe.Initialise();

            EliteConfigInstance.InstanceOptions = CurrentEliteOptions;
            EliteConfigInstance.InstanceConfig = CurrentEliteConfig;

            theme = new ThemeList();
            theme.LoadBaseThemes();
            theme.SetThemeByName("Elite Verdana Small");
            //Theme.Current.WindowsFrame = true;
            //Theme.Current.FontSize = 12;

            string cmdline = Environment.CommandLine;
            if (cmdline.ContainsIIC("Binding"))
            {
                panelTest.Visible = false;
                utbe = new UnitTestBindingsEditor();
                Controls.Add(utbe);
                Controls.SetChildIndex(utbe, 0);
                utbe.Dock = DockStyle.Fill;

                Theme.Current.ApplyStd(this);

                utbe.Init();
            }
            else if (cmdline.ContainsIIC("ModuleDisplay"))
            {
                panelTest.Visible = false;
                utmd = new UnitTestModuleDisplay();
                Controls.Add(utmd);
                Controls.SetChildIndex(utmd, 0);
                utmd.Dock = DockStyle.Fill;

                Theme.Current.ApplyStd(this);

                utmd.Init();
            }
            else
            {
                Theme.Current.ApplyStd(this);

                BaseUtils.UnitTests.Check.TestResult = Test;            // hook up responders to checkers
                BaseUtils.UnitTests.Check.NewSection = Section;

                // all test marked with 
                tests = BaseUtils.UnitTests.Check.GetTests(Assembly.GetExecutingAssembly());

                timer.Tick += T_Tick;

                panelTest.Dock = DockStyle.Fill;
                timer.Start();
                Log("Begin");
            }
        }

        #region Unittests

     //   [System.Diagnostics.DebuggerHidden()]

        private void Log(string x, Font fnt = null, Color? color=null)
        {
            if (fnt != null)
                  richTextBoxLog.SelectionFont = fnt;
            richTextBoxLog.SelectionColor = color.HasValue ? color.Value : Theme.Current.TextBlockForeColor;
            richTextBoxLog.AppendText(x);
            richTextBoxLog.AppendText(Environment.NewLine);
            richTextBoxLog.Select(richTextBoxLog.Text.Length, richTextBoxLog.Text.Length);
            richTextBoxLog.ScrollToCaret();
            //  System.Diagnostics.Debug.WriteLine($"UnitTest Log : {x}");
            Application.DoEvents();
        }

        private void T_Tick(object sender, EventArgs e)
        {
            timer.Stop();
            if (testset < tests.Count)
            {
                Log($"Execute {testset+1}:{tests[testset].Name}", color:Color.LightCyan);
                testno = 0;
                testfailures = 0;
                section = "?";

                AppTicks.TickCountLapDelta("UnitTests", true);

                try
                {
                    tests[testset].Invoke(null, new Object[] { });
                }
                catch(Exception ex)
                {
                    Log($"!!Exception running test {testset+1}:{tests[testset].Name}" + Environment.NewLine + ex.InnerException.Message + Environment.NewLine + ex.InnerException.StackTrace);
                    testfailures++;
                }

                int time = AppTicks.TickCountLapDelta("UnitTests").Item2;

                Section("?");

                Log($"Completed {testset+1}:{tests[testset].Name} in {time}ms Totals failed {testfailures} out of {totaltests} tests", color: Color.LightGreen);
                

                testset++;
                timer.Start();
            }
            else
            {
                Log("");
                if ( totalfailures == 0 )
                    Log($"Finished. Success tests {totaltests}", new Font("Arial", 14), color: Color.FromArgb(0,255,0));
                else
                    Log($"Finished. Failed {totalfailures}/{totaltests}", new Font("Arial", 14), color: Color.Red);

            }
        }

        private void Section(string newsection)
        {
            if (testno > 0 )
            {
                totaltests += testno;
                totalfailures += testfailures;
                Log($"       Completed Section {section}: Failures {testfailures}/{testno}");
            }

            testno = 0;
            testfailures = 0;
            section = newsection;
        }

        public void Test( bool passed, string msg = "")
        {
            testno++;
            if (!passed)
            {
                testfailures++;
                Log($"...Failed Test {section}:{testno} {msg}");
            }
        }

        public static bool CheckEvent<T>(string s)
        {
            System.Diagnostics.Debug.WriteLine("Event : " + s);  
            var je = JournalEntry.CreateJournalEntry(s);
            bool ret = je != null && je is T;
            return ret;
        }

        #endregion

        private void extButtonDrawnClose_Click(object sender, EventArgs e)
        {
            utbe?.Stop();
            Close();
        }


        #region ConfigOptions

        public static EliteOptions CurrentEliteOptions = new EliteOptions();
        public static EliteConfig CurrentEliteConfig = new EliteConfig();

        public class EliteConfig : IEliteConfig
        {
            public WebExternalDataLookup WebLookup { get; set; } = WebExternalDataLookup.None;
            public DateTime ConvertTimeToSelectedFromUTC(DateTime t)
            {
                return t;
            }
        }

        public class EliteOptions : IEliteOptions
        {

            public string SystemDatabasePath => throw new NotImplementedException();

            public string UserDatabasePath => throw new NotImplementedException();

            public bool ForceBetaOnCommander => throw new NotImplementedException();

            public bool DisableJournalMerge => throw new NotImplementedException();

            public bool DisableJournalRemoval => throw new NotImplementedException();

            public bool DisableBetaCommanderCheck => throw new NotImplementedException();

            public string ScanCachePath => throw new NotImplementedException();

            public bool ScanCacheEnabled => false;

            public bool SetEDDNforNewCommanders => throw new NotImplementedException();

            public bool VerboseOutput => true;
        }

        #endregion


        int testset = 0;
        int testno = 0;
        int testfailures = 0;
        int totaltests = 0;
        int totalfailures = 0;
        string section = "";
        Timer timer = new Timer() { Interval = 100 };
        List<MethodInfo> tests;

        UnitTestBindingsEditor utbe = null;
        UnitTestModuleDisplay utmd = null;

    }

}

