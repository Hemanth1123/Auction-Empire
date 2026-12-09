# Auction Empire — v0.1 prototype

Offline first-person 3D auction/business simulation. All money is virtual. This is a minimal Unity source project, not a compiled executable. No external art, plug-ins or paid services are needed. The room, four NPC stand-ins, and six product models are created from primitive meshes at runtime. Built-in rendering pipeline; Unity 6.0 (6000.0.38f1 project baseline). Other Unity 6 releases may prompt for an upgrade. Unity was not installed in the creation environment, so compilation, visual rendering, tests and builds remain to be run locally.

## Quick start
1. Install Unity Hub and a Unity 6 editor (Windows Build Support if building for Windows).
2. Extract the ZIP. In Unity Hub, Add > Add project from disk, then select the extracted `AuctionEmpire` folder (contains Assets, Packages, ProjectSettings).
3. Open the project and allow Unity to import the scripts. If prompted, use the installed Unity 6 version; the project is intentionally minimal and Unity will generate default settings and .meta files.
4. In the Unity menu, choose **Auction Empire > 1. Open Prototype Scene**. This generates and saves the empty scene and registers it for building. The room itself appears only when the game runs.
5. Press Play and maximize the Game view. Use a 16:9 resolution (1280x720 or 1920x1080 recommended).
6. Optional: choose **Auction Empire > 2. Run Logic Self Tests** outside Play mode; inspect the Console for the result.
7. To build: choose **Auction Empire > 3. Build Windows Prototype**, select a folder, and keep the .exe together with its generated data folder. A Windows build module is required.

## Controls
- WASD: walk around the room. Click the Game view first for keyboard focus.
- Right mouse drag over the world: look around, or rotate the inspected object.
- Inspect product: switch to close-up camera and unlock condition and price estimate.
- Rotate < / Rotate >: rotate the current object.
- Open auction: start the live eight-second countdown. Every valid bid resets the timer.
- BID: place the next minimum bid if you have sufficient cash and are not leading.
- Pass: skip the lot or withdraw if not the leading bidder. A leading bid is binding.
- Sell: immediately resell purchased stock at the revealed simulated market price.
- Next auction: advance to the next item. Six categories repeat with randomized condition and values.

## Architecture
- `AuctionCore.cs`: engine-independent domain model, seeded random lot generation, auction states, AI limits, wallet, inventory and realized profit.
- `AuctionBootstrap.cs`: runtime entry point, creates room and UI after scene load.
- `AuctionRoom.cs`: procedural environment, lighting, materials, player movement, close-up product camera, six geometric products and stand-in NPCs.
- `AuctionHUD.cs`: responsive IMGUI controls, countdown, auction messages, inventory and resale.
- `AuctionEmpireEditor.cs`: scene generator, deterministic rule checks and Windows build menu.

## Auction rules
Each player begins with $5,000. Product value varies by condition and simulated market variation. An appraisal exposes a range rather than an exact value. Three AI bidders each have distinct, randomized maximum valuations. They bid only if they can afford the next increment within that valuation. The player may not bid against themself, exceed cash, or withdraw while leading. Winning deducts the final bid once and puts the item into inventory. Reselling credits market value and records profit/loss. Passing ends the player's participation immediately. There is no real-money bidding.

## Verification and limitations
The self-test menu checks initial state, inspection, opening bid, binding bids, settlement, no double settlement, resale accounting, duplicate sales, round progression, pass, and AI settlement. It is authored but has not been executed here. Test locally: walk into walls, inspect/rotate all six products, allow AI to win, win an auction, sell an item, pass a lot, run several rounds and confirm wallet arithmetic. The editor scene is generated on first use. All objects are placeholder primitives (not production art); condition is represented by metadata, not visual damage. No persistence, multiplayer, audio, voice, animation, true authentication, real market prices, or built binary yet. The session resets when Play stops. The source uses an event-driven IMGUI keyboard/mouse path to avoid input-system dependencies.

## Next iteration
Replace the primitive models with licensed GLB/FBX assets and PBR materials; add sound/auctioneer animation, save files, more venues, repair system, AI personas, and polished UI. Evaluate the asset budget and validate engine import before claiming game-ready quality.
