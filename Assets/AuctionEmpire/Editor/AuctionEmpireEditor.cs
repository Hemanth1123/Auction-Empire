using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AuctionEmpire.EditorTools
{
    public static class AuctionEmpireEditor
    {
        const string ScenePath="Assets/AuctionEmpire/Scenes/AuctionHall.unity";
        [MenuItem("Auction Empire/1. Open Prototype Scene")]
        public static void OpenPrototype()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if(!File.Exists(ScenePath))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            else EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            Debug.Log("Auction Empire: press Play. The room and HUD are built at runtime.");
        }
        [MenuItem("Auction Empire/2. Run Logic Self Tests")]
        public static void Test()
        {
            int checks=0;
            void Check(bool ok,string message){ if(!ok)throw new Exception("Auction Empire test failed: "+message); checks++; }
            var g=new AuctionGame(17);
            Check(g.Cash==5000 && g.Round==1 && g.Phase==AuctionPhase.Preview,"initial state");
            Check(!g.Bid() && !g.PrepareNext(),"preview rules");
            Check(g.Inspect() && g.Inspected,"inspection");
            Check(g.Start() && g.Bid(),"first bid");
            Check(g.CurrentBid==g.Current.Opening && g.Leader==AuctionGame.Player,"opening price");
            Check(!g.Bid() && !g.Pass() && !g.PrepareNext(),"binding leading bid");
            // A tick equal to the remaining time ends the round, avoiding an artificial AI response.
            g.Tick(AuctionGame.BidWindow);
            Check(g.Phase==AuctionPhase.Won && g.Inventory.Count==1,"winner settlement");
            int cost=g.CurrentBid, value=g.Current.MarketValue;
            Check(g.Cash==5000-cost,"deduct exactly once");
            g.Tick(10); Check(g.Inventory.Count==1,"no double settlement");
            Check(g.Sell(0) && g.Cash==5000-cost+value && g.RealizedProfit==value-cost,"resale accounting");
            Check(!g.Sell(0) && g.Inventory.Count==0,"no duplicate sale");
            Check(g.PrepareNext() && g.Round==2 && !g.Inspected,"new lot");
            Check(g.Pass() && g.Phase==AuctionPhase.Passed,"pass preview");
            Check(g.PrepareNext() && g.Start(),"next live round");
            for(int i=0;i<500 && g.Phase==AuctionPhase.Live;i++)g.Tick(.25f);
            Check(g.Phase==AuctionPhase.Lost && g.Cash==5000-cost+value,"AI or no-bid settlement");
            Debug.Log("Auction Empire: "+checks+" logic checks passed.");
        }
        [MenuItem("Auction Empire/3. Build Windows Prototype")]
        public static void BuildWindows()
        {
            if(!File.Exists(ScenePath)){Debug.LogError("Open Prototype Scene first.");return;}
            string folder=EditorUtility.SaveFolderPanel("Select Windows build output folder","","");
            if(string.IsNullOrEmpty(folder))return;
            var report=BuildPipeline.BuildPlayer(new[]{ScenePath},Path.Combine(folder,"AuctionEmpire.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("Auction Empire build result: "+report.summary.result);
        }
    }
}
