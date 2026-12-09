using UnityEngine;

namespace AuctionEmpire
{
    public sealed class AuctionBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<AuctionBootstrap>() != null) return;
            new GameObject("Auction Empire Runtime").AddComponent<AuctionBootstrap>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            var room = gameObject.AddComponent<AuctionRoom>();
            room.Build();
            var hud = gameObject.AddComponent<AuctionHUD>();
            hud.Initialize(new AuctionGame(System.Environment.TickCount), room);
        }
    }
}
