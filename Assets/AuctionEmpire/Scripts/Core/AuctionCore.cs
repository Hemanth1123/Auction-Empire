using System;
using System.Collections.Generic;

namespace AuctionEmpire
{
    public enum AuctionPhase { Preview, Live, Won, Lost, Passed }
    public enum ProductKind { Watch, Crate, Laptop, Radio, Chair, Camera }

    public sealed class Lot
    {
        public readonly string Name, Description, Condition;
        public readonly ProductKind Kind;
        public readonly int Opening, Step, MarketValue, EstimateLow, EstimateHigh;
        public Lot(string name, ProductKind kind, string description, string condition,
            int opening, int step, int marketValue, int estimateLow, int estimateHigh)
        {
            Name = name; Kind = kind; Description = description; Condition = condition;
            Opening = opening; Step = step; MarketValue = marketValue;
            EstimateLow = estimateLow; EstimateHigh = estimateHigh;
        }
    }

    public sealed class Purchase
    {
        public readonly Lot Lot;
        public readonly int Cost;
        public Purchase(Lot lot, int cost) { Lot = lot; Cost = cost; }
    }

    public sealed class AuctionGame
    {
        public const int InitialCash = 5000;
        public const float BidWindow = 8f;
        public const string Player = "You";
        readonly Random rng;
        readonly List<Purchase> inventory = new List<Purchase>();
        readonly string[] names = { "Morgan (dealer)", "Riley (collector)", "Casey (reseller)" };
        readonly int[] limits = new int[3];
        float aiDelay;
        public int Cash { get; private set; } = InitialCash;
        public int RealizedProfit { get; private set; }
        public int Round { get; private set; }
        public Lot Current { get; private set; }
        public AuctionPhase Phase { get; private set; }
        public int CurrentBid { get; private set; }
        public string Leader { get; private set; }
        public float Remaining { get; private set; }
        public bool Inspected { get; private set; }
        public string Message { get; private set; }
        public IReadOnlyList<Purchase> Inventory => inventory.AsReadOnly();
        public int NextBid => Leader == null ? Current.Opening : CurrentBid + Current.Step;
        public bool CanBid => Phase == AuctionPhase.Live && Leader != Player && Cash >= NextBid;

        public AuctionGame(int seed) { rng = new Random(seed); PrepareNext(); }

        public bool PrepareNext()
        {
            if (Phase == AuctionPhase.Live || (Current != null && Phase == AuctionPhase.Preview)) return false;
            Round++;
            Current = MakeLot((Round - 1) % 6);
            Phase = AuctionPhase.Preview; Leader = null; CurrentBid = 0;
            Remaining = BidWindow; Inspected = false;
            Message = "Inspect the lot before opening the auction.";
            // Independent buyer valuations. All are capped by simulated buying power.
            for (int i = 0; i < limits.Length; i++)
            {
                double factor = (i == 0 ? 0.73 : i == 1 ? 0.98 : 0.84) + rng.NextDouble() * 0.40 - 0.20;
                limits[i] = Math.Min(6500, Math.Max(0, (int)(Current.MarketValue * factor)));
            }
            return true;
        }

        Lot MakeLot(int index)
        {
            string[] names = { "Vintage pocket watch", "Sealed storage crate", "Gaming laptop", "Retro radio", "Antique chair", "Film camera" };
            string[] descriptions = { "Brass finish and engraved cover.", "Contents are unknown until purchased.", "Portable gaming computer with a worn shell.", "Wooden cabinet with a tuning dial.", "Carved timber frame and padded seat.", "Mechanical camera with a detachable lens." };
            int[] values = { 1200, 850, 1450, 560, 900, 1100 };
            int[] openings = { 250, 150, 450, 100, 200, 300 };
            int[] steps = { 50, 50, 100, 25, 50, 50 };
            int quality = rng.Next(0, 3);
            string[] conditions = { "Worn", "Good", "Excellent" };
            double[] factors = { 0.62, 1.0, 1.32 };
            int value = Math.Max(25, (int)(values[index] * factors[quality] * (0.85 + rng.NextDouble() * 0.30) / 5) * 5);
            int low = (int)(value * 0.72 / 25) * 25;
            int high = (int)Math.Ceiling(value * 1.28 / 25) * 25;
            return new Lot(names[index], (ProductKind)index, descriptions[index], conditions[quality], openings[index], steps[index], value, low, high);
        }

        public bool Inspect()
        {
            if (Phase != AuctionPhase.Preview) return false;
            Inspected = true; Message = "Appraisal estimate unlocked. Actual resale value remains hidden."; return true;
        }

        public bool Start()
        {
            if (Phase != AuctionPhase.Preview) return false;
            Phase = AuctionPhase.Live; Remaining = BidWindow; aiDelay = 1.4f;
            Message = "Auctioneer: Who will open the bidding?"; return true;
        }

        public bool Bid()
        {
            if (!CanBid) return false;
            PlaceBid(Player); return true;
        }

        void PlaceBid(string bidder)
        {
            CurrentBid = NextBid; Leader = bidder; Remaining = BidWindow;
            aiDelay = 1.1f + (float)rng.NextDouble() * 1.5f;
            Message = bidder + " bids $" + CurrentBid + ".";
        }

        public bool Pass()
        {
            // A leading bid is binding: the player cannot withdraw it.
            if ((Phase != AuctionPhase.Preview && Phase != AuctionPhase.Live) || Leader == Player) return false;
            Phase = AuctionPhase.Passed; Message = "You passed this lot. No cash was spent."; return true;
        }

        public void Tick(float seconds)
        {
            if (Phase != AuctionPhase.Live || seconds <= 0) return;
            Remaining = Math.Max(0, Remaining - seconds); aiDelay -= seconds;
            if (Remaining <= 0) { Close(); return; }
            if (aiDelay > 0) return;
            int start = rng.Next(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                int candidate = (start + i) % names.Length;
                if (Leader != names[candidate] && limits[candidate] >= NextBid)
                { PlaceBid(names[candidate]); return; }
            }
            aiDelay = 0.75f;
        }

        void Close()
        {
            if (Leader == Player)
            {
                Cash -= CurrentBid; inventory.Add(new Purchase(Current, CurrentBid));
                Phase = AuctionPhase.Won; Message = "SOLD! The product is now in your inventory.";
            }
            else { Phase = AuctionPhase.Lost; Message = Leader == null ? "No bids. Lot closed." : "SOLD to " + Leader + "."; }
        }

        public bool Sell(int index)
        {
            if (index < 0 || index >= inventory.Count) return false;
            Purchase item = inventory[index]; inventory.RemoveAt(index);
            Cash += item.Lot.MarketValue; RealizedProfit += item.Lot.MarketValue - item.Cost;
            Message = "Sold " + item.Lot.Name + " for $" + item.Lot.MarketValue + "."; return true;
        }
    }
}
