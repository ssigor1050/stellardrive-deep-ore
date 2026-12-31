using System;
using System.Collections.Generic;
using MelonLoader;
using SDModKit;
using SDModKit.Api;
using SDModKit.Configuration;
using SDModKit.Content;
using SDModKit.Game;
using SDModKit.UI;
using UnityEngine;

[assembly: MelonInfo(typeof(DeepOre.Plugin), "Deep Ore", "0.2.2", "ssigor1050", "https://github.com/ssigor1050/stellardrive-deep-ore")]
[assembly: MelonGame("CuriousOwlGames", "StellarDrive")]
[assembly: MelonAdditionalDependencies("SDModKit")]

namespace DeepOre
{
    public sealed class Plugin : MelonMod
    {
        public const string Guid = "stellardrive.deepore";
        internal static MelonLogger.Instance Log;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            try
            {
                ContentRegistry.Behaviour("do_crusher", () => new Crusher());
                ContentRegistry.Behaviour("do_concentrator", () => new Concentrator());
                ContentRegistry.Behaviour("do_furnace", () => new Furnace());
                ContentRegistry.Behaviour("do_prospector", () => new Prospector());
                ContentRegistry.Behaviour("do_extractor", () => new Extractor());

                ContentPack pack = ContentRegistry.LoadEmbedded(typeof(Plugin).Assembly, "DeepOre.pack.json");
                ModKit.Register(new OreMod(), ConfigFile.For(Guid));
                if (pack == null) Log.Error("The parts file did not load, so no parts were added.");
                else foreach (string problem in pack.Problems) Log.Warning(problem);
                Log.Msg("Deep Ore is ready.");
            }
            catch (Exception error)
            {
                Log.Error("Deep Ore could not start, the game is left as it was: " + error);
            }
        }

        private float _nextDress;

        /// <summary>The game can rebuild its part models, so the moving pieces are put back now and then.</summary>
        public override void OnUpdate()
        {
            if (Time.unscaledTime < _nextDress) return;
            _nextDress = Time.unscaledTime + 3f;
            try { Models.Dress(); }
            catch (Exception error) { Log.Warning("Deep Ore could not add the moving parts: " + error.Message); }
        }
    }

    public sealed class OreMod : SDMod
    {
        private ConfigEntry<bool> _oreDrops;
        private ConfigEntry<bool> _verbose;
        private ConfigEntry<int> _testItems;
        private ConfigEntry<bool> _testOnLoad;
        private float _testWait;
        private float _nextScan;

        public override string Id => Plugin.Guid;
        public override string Name => "Deep Ore";
        public override bool HostOnly => true;

        public override void OnRegistered()
        {
            _oreDrops = Config.Bind("World", "OreDrops", true, "Rocks give ore instead of finished metal.");
            _verbose = Config.Bind("Diagnostics", "VerboseLog", false, "Write what the mod does to the rocks into the log.");
            _testItems = Config.Bind("Testing", "ItemsPerKind", 10, "How many of each item the test bench puts in a chest or a pocket.");
            _testOnLoad = Config.Bind("Testing", "ChestsOnLoad", true, "Build the test chests by themselves a few seconds after a world loads. A ship that already has chests is left alone.");
            AddPage("Deep Ore", Draw);
        }

        public override void OnWorldEnter()
        {
            Machine.Forget();
            RockDrops.Forget();
            _nextScan = 0f;
            _testWait = _testOnLoad.Value ? 6f : 0f;
        }

        public override void OnUpdate()
        {
            if (_testWait > 0f)
            {
                _testWait -= Time.unscaledDeltaTime;
                if (_testWait <= 0f)
                {
                    try { TestBench.ChestsOnce(_testItems.Value); }
                    catch (Exception error) { Plugin.Log.Error("The test bench failed: " + error); }
                    Plugin.Log.Msg("Test bench: " + TestBench.Report);
                }
            }
            if (!_oreDrops.Value) return;
            if (!GameRefs.IsServer) return;
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + 4f;
            try
            {
                int before = RockDrops.Changed;
                RockDrops.Apply();
                if (_verbose.Value && RockDrops.Changed != before)
                    Plugin.Log.Msg("rocks holding ore: " + RockDrops.Changed);
            }
            catch (Exception error)
            {
                Plugin.Log.Error("Deep Ore could not change the rocks: " + error);
            }
        }

        private void Draw()
        {
            try { DrawInner(); }
            catch (Exception error) { ModUi.Note("Deep Ore could not draw its page: " + error.Message); }
        }

        private void DrawInner()
        {
            ModUi.Hosting();
            ModUi.Section("Rocks", delegate
            {
                ModUi.Row("Ore instead of metal", delegate { ModUi.Label(_oreDrops.Value ? "on" : "off"); });
                ModUi.Row("Rocks changed", delegate { ModUi.Label(RockDrops.Changed.ToString()); });
                ModUi.Row("Rocks left alone", delegate { ModUi.Label(RockDrops.Skipped.ToString()); });
                if (!RockDrops.Ready)
                    ModUi.Note("Rock drops are not being changed: " + (RockDrops.Problem ?? "unknown reason"));
                foreach (KeyValuePair<string, int> pair in RockDrops.Seen)
                    ModUi.Row(pair.Key, delegate { ModUi.Label(pair.Value.ToString()); });
            });
            ModUi.Section("Items", delegate
            {
                ModUi.Row("Slot access", delegate
                {
                    ModUi.Label(Slots.Ready ? "working" : "broken: " + Slots.Problem);
                });
            });
            ModUi.Section("Test bench", delegate
            {
                ModUi.Row("Chests", delegate
                {
                    if (ModUi.Button("Build and fill", 150f)) TestBench.Chests(_testItems.Value);
                });
                ModUi.Row("Research", delegate
                {
                    if (ModUi.Button("Unlock all", 150f)) TestBench.Unlock();
                });
                ModUi.Row("Pockets", delegate
                {
                    if (ModUi.Button("Give everything", 150f)) TestBench.Pockets(_testItems.Value);
                });
                ModUi.Note(TestBench.Report);
            });
            ModUi.Section("Chain", delegate
            {
                foreach (Recipe recipe in RecipeBook.All)
                    ModUi.Row(recipe.Kind.ToString(), delegate { ModUi.Label(recipe.ToString()); });
            });
        }
    }
}
