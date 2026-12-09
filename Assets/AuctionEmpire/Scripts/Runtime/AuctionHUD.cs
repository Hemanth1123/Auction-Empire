using UnityEngine;

namespace AuctionEmpire
{
    public sealed class AuctionHUD : MonoBehaviour
    {
        AuctionGame game;
        AuctionRoom room;
        Vector2 scroll;
        GUIStyle heading, sub, body, small, button, panel;
        bool initialized;
        public void Initialize(AuctionGame session, AuctionRoom world)
        { game=session; room=world; room.ShowLot(game.Current); initialized=true; }
        void Update()
        {
            if (!initialized) return;
            game.Tick(Time.deltaTime);
            room.View.rect = new Rect(0,0,.66f,1);
        }
        string Money(int amount) => "$"+amount.ToString("N0");
        void Styles()
        {
            if (heading!=null) return;
            heading=new GUIStyle(GUI.skin.label){fontSize=27,fontStyle=FontStyle.Bold,wordWrap=true};
            sub=new GUIStyle(GUI.skin.label){fontSize=19,fontStyle=FontStyle.Bold,wordWrap=true};
            body=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true};
            small=new GUIStyle(GUI.skin.label){fontSize=12,wordWrap=true};
            button=new GUIStyle(GUI.skin.button){fontSize=15,fontStyle=FontStyle.Bold};
            panel=new GUIStyle(GUI.skin.box);
            heading.normal.textColor=new Color(1,.88f,.64f);
            sub.normal.textColor=Color.white; body.normal.textColor=new Color(.92f,.93f,.95f); small.normal.textColor=new Color(.75f,.79f,.82f);
        }
        bool Action(Rect rect, string title, bool enabled=true)
        {
            bool previous=GUI.enabled; GUI.enabled=enabled;
            bool clicked=GUI.Button(rect,title,button); GUI.enabled=previous; return clicked;
        }
        void Tint(Rect rect, Color color)
        { var original=GUI.color; GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=original; }
        void OnGUI()
        {
            if (!initialized) return;
            Styles();
            Matrix4x4 original=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));
            room.HandleInput(Event.current,new Rect(0,76,845,600));
            Tint(new Rect(0,0,845,76),new Color(.045f,.055f,.07f,.93f));
            GUI.Label(new Rect(22,8,500,36),"AUCTION EMPIRE",heading);
            GUI.Label(new Rect(24,43,770,23),"FIRST PERSON AUCTION SIMULATOR  /  LOT "+game.Round.ToString("00"),small);
            Tint(new Rect(0,672,845,48),new Color(.045f,.055f,.07f,.93f));
            GUI.Label(new Rect(18,680,810,35),room.Inspecting?"INSPECTION: right-drag to rotate the item, or use the rotation buttons.":"WASD: walk   |   Right mouse drag: look around   |   Use the panel to inspect and bid",body);
            Tint(new Rect(845,0,435,720),new Color(.065f,.075f,.095f,1));
            Tint(new Rect(845,0,3,720),new Color(.73f,.53f,.28f,1));
            GUI.Label(new Rect(865,12,395,38),"AUCTION CONTROL",heading);
            GUI.Label(new Rect(865,53,395,26),"Cash: "+Money(game.Cash)+"   |   P/L: "+Money(game.RealizedProfit),sub);
            GUI.Label(new Rect(865,82,395,55),game.Current.Name,heading);
            GUI.Label(new Rect(865,138,395,36),game.Current.Description,body);
            GUI.Label(new Rect(865,174,395,24),"Status: "+game.Phase+"   |   Opening: "+Money(game.Current.Opening),body);
            GUI.Label(new Rect(865,201,395,40),game.Inspected?"Condition: "+game.Current.Condition+"\nEstimate: "+Money(game.Current.EstimateLow)+" – "+Money(game.Current.EstimateHigh):"Condition and estimate: inspect the item.",body);
            GUI.Label(new Rect(865,245,395,25),"Current bid: "+(game.Leader==null?"None":Money(game.CurrentBid)),sub);
            GUI.Label(new Rect(865,272,395,24),"Leading bidder: "+(game.Leader??"—"),body);
            GUI.Label(new Rect(865,300,395,38),game.Phase==AuctionPhase.Live?"Time remaining: "+Mathf.CeilToInt(game.Remaining)+"s":game.Phase==AuctionPhase.Won?"Resale value: "+Money(game.Current.MarketValue):"Next bid: "+Money(game.NextBid),sub);
            Tint(new Rect(865,336,395,5),new Color(.22f,.25f,.30f));
            if(game.Phase==AuctionPhase.Live) Tint(new Rect(865,336,395*Mathf.Clamp01(game.Remaining/AuctionGame.BidWindow),5),new Color(.84f,.59f,.27f));
            GUI.Label(new Rect(865,349,395,42),game.Message,body);
            bool preview=game.Phase==AuctionPhase.Preview, live=game.Phase==AuctionPhase.Live;
            if (preview)
            {
                if(Action(new Rect(865,397,194,37),room.Inspecting?"Exit inspection":"Inspect product")) { if(!room.Inspecting)game.Inspect(); room.SetInspection(!room.Inspecting); }
                if(Action(new Rect(1066,397,194,37),"Open auction")) {room.SetInspection(false);game.Start();}
                if(Action(new Rect(865,439,94,30),"Rotate <",room.Inspecting))room.RotateLot(-30);
                if(Action(new Rect(965,439,94,30),"Rotate >",room.Inspecting))room.RotateLot(30);
                if(Action(new Rect(1066,439,194,30),"Pass lot")){room.SetInspection(false);game.Pass();}
            }
            else if (live)
            {
                if(Action(new Rect(865,397,395,40),"BID "+Money(game.NextBid),game.CanBid))game.Bid();
                if(Action(new Rect(865,443,395,26),"Pass / withdraw",game.Leader!=AuctionGame.Player))game.Pass();
            }
            else
            {
                if(Action(new Rect(865,397,395,42),"Next auction")){room.SetInspection(false); if(game.PrepareNext())room.ShowLot(game.Current);}
            }
            GUI.Label(new Rect(865,480,395,26),"INVENTORY  ("+game.Inventory.Count+")",sub);
            GUI.Label(new Rect(865,509,395,19),"Sell purchased lots at their revealed market value.",small);
            Rect outer=new Rect(865,532,395,132);
            float contentHeight=Mathf.Max(130,game.Inventory.Count*50);
            scroll=GUI.BeginScrollView(outer,scroll,new Rect(0,0,373,contentHeight));
            int sellIndex=-1;
            if(game.Inventory.Count==0)GUI.Label(new Rect(0,7,365,35),"No items yet. Win an auction to build inventory.",body);
            for(int i=0;i<game.Inventory.Count;i++)
            {
                var p=game.Inventory[i]; float y=i*50;
                GUI.Label(new Rect(0,y,260,21),p.Lot.Name,body);
                GUI.Label(new Rect(0,y+22,260,20),"Paid "+Money(p.Cost)+"  |  Value "+Money(p.Lot.MarketValue),small);
                if(Action(new Rect(270,y+6,95,30),"Sell"))sellIndex=i;
            }
            GUI.EndScrollView(); if(sellIndex>=0)game.Sell(sellIndex);
            GUI.Label(new Rect(865,681,395,30),"OFFLINE PROTOTYPE  /  VIRTUAL CURRENCY ONLY",small);
            GUI.matrix=original;
        }
    }
}
