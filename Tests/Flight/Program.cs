using System;
using Skyrage;

static void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    Console.WriteLine("PASS  " + label);
}

static FlightModel AtWheel()
{
    var f = new FlightModel();
    for (int i = 0; i < 3; ++i) f.Step(1, 0, 1, 0, 0);
    if (!f.ToggleHelm()) throw new Exception("Helm is unreachable");
    return f;
}

var ship = new FlightModel();
Check(!ship.ToggleHelm(), "Cannot take controls remotely");
ship.Step(1, 0, 1, 0, 0);
ship.Step(1, 1, 0, 0, 0);
Check(ship.X > .8f && ship.X < .9f, "Intact table blocks walking");
Check(ship.StartEncounter() && !ship.StartEncounter(), "Warning cannot stack");
ship.Step(1, 0, 0, 0, 0);
ship.Step(1, 0, 0, 0, 0);
Check(!ship.Breached && !ship.Repair(), "Hull stays intact through warning");
ship.Step(1, 0, 0, 0, 0);
Check(ship.Breached && !ship.StartEncounter(), "One breach per encounter");
ship.Step(.5f, 1, 0, 0, 0);
Check(ship.Falling && !ship.Repair(), "Lost floor drops player, blocks rebuild");
ship.Step(1, 0, 0, 0, 0);
Check(!ship.Falling && ship.Z < -3 && ship.Breached && ship.Repair(), "Respawn on solid deck and repair");
ship.Step(1, 0, 1, 0, -90);
Check(ship.X < -0.7f && ship.X > -0.9f, "Look-relative movement stops at bunk");
ship.Step(1, 0, -1, 0, -90);
Check(ship.X > 2 && ship.X < FlightModel.HalfWidth, "Outer wall retains player");
var pilot = AtWheel();
for (int i = 0; i < 40; i++) pilot.Step(1, 1, 1, 1, 0);
Check(pilot.Altitude == FlightModel.MaxAltitude && pilot.Speed == 26 && pilot.Bank < -5, "Climb and throttle limits, bank on turn");
Check(pilot.Heading >= 0 && pilot.Heading < 360 && pilot.X == 0 && pilot.NearHelm, "Crew stays at helm during turns");
for (int i = 0; i < 60; i++) pilot.Step(1, 0, -1, -1, 0);
Check(pilot.Altitude == FlightModel.MinAltitude && pilot.Speed == 0, "Descent and stop limits");
pilot.Step(1, 1, 1, 0, 0);
float heading = pilot.Heading, speed = pilot.Speed;
pilot.ToggleHelm();
pilot.Step(1, 0, -1, 1, 0);
Check(pilot.Speed == speed && pilot.Heading == heading && pilot.Z < .1f, "Walk away with course and speed held");
var fast = AtWheel();
var slow = AtWheel();
for (int i = 0; i < 240; i++) fast.Step(1f / 120, 1, 1, 1, 0);
for (int i = 0; i < 40; i++) slow.Step(1f / 20, 1, 1, 1, 0);
Check(Math.Abs(fast.East - slow.East) < .2 && Math.Abs(fast.Heading - slow.Heading) < .1, "Comparable flight at 20 and 120 fps");
Check(FlightModel.Wrap(321) == -319 && FlightModel.Wrap(-321) == 319, "World wrap in either direction");

var loop = new FlightModel();
loop.Step(1, 0, 1, 0, 0);
for (int i = 0; i < 50; ++i)
{
    if (!loop.StartEncounter()) throw new Exception("Trigger locked");
    for (int t = 0; t < 30; t++) loop.Step(.1f, 0, 0, 0, 0);
    if (!loop.Breached || loop.Countdown > 0) throw new Exception("Missed breach");
    loop.Step(.27f, 1, 0, 0, 0);
    if (loop.Falling || loop.Repair()) throw new Exception("Repaired inside table");
    loop.Step(.27f, -1, 0, 0, 0);
    if (!loop.Repair()) throw new Exception("Could not restore");
    loop.Step(.5f, 1, 0, 0, 0);
    if (loop.X > .88f || loop.Falling) throw new Exception("Lost collision on restore");
    loop.Step(loop.X / 3.4f, -1, 0, 0, 0);
}
Check(!loop.Breached, "50 breach cycles preserve table clearance and collision");
var bridge = AtWheel();
bridge.StartEncounter();
for (int t = 0; t < 3; ++t) bridge.Step(1, -1, 0, 1, 90);
Check(bridge.Piloting && bridge.Breached && !bridge.Falling, "Starboard hit leaves helm usable");
bridge.ToggleHelm();
bridge.Step(1, 0, -1, 0, 0);
bridge.Step(.5f, 0, 1, 0, 90);
Check(bridge.Falling, "Walking forward toward the broken window drops through deck");

var recovery = new FlightModel();
var reference = new FlightModel();
recovery.StartEncounter();
for (int i = 0; i < 3; ++i)
{
    recovery.Step(1, 0, 0, 0, 0);
    reference.Step(1, 0, 0, 0, 0);
}
recovery.Step(1, 0, 1, 0, 0);
recovery.Step(1, 1, 0, 0, 0);
recovery.Step(1, 0, 0, 0, 0);
for (int i = 0; i < 3; i++) reference.Step(1, 0, 0, 0, 0);
Check(!recovery.Falling && Math.Abs(recovery.North - reference.North) < .001f,
    "Respawning cannot lose the remaining flight time in a frame");

var beside = new FlightModel();
beside.Step(1, 0, 1, 0, 0);
beside.Step(.64f, 0, 1, 0, 0);
beside.Step(.28f, 1, 0, 0, 0);
beside.Step(1, 0, 1, 0, 0);
Check(!beside.ToggleHelm(), "No snapping through the wheel from the side");

foreach (int fps in new[] { 20, 30, 60, 120, 144 })
{
    var timed = new FlightModel();
    timed.StartEncounter();
    float dt = 1f / fps;
    for (int i = 1; i < fps * 3; i++) timed.Step(dt, 0, 0, 0, 0);
    if (timed.Breached || !timed.ShowRival) throw new Exception("Early impact");
    timed.Step(dt, 0, 0, 0, 0);
    Check(timed.Breached && timed.Countdown == 0 && timed.ShowRival, $"Impact at three seconds ({fps} fps)");
    for (int i = 0; i < 14; i++) timed.Step(1, 0, 0, 0, 0);
    if (timed.ShowRival || !timed.Breached || !timed.Repair() || timed.EncounterTime >= 0)
        throw new Exception("Unexpected encounter lifecycle");
}

var edge = new FlightModel();
edge.Step(1, 0, 1, 0, 0);
edge.Step(.64f, 0, 1, 0, 0);
edge.Step(.54f, 1, 0, 0, 0);
edge.Step(.10f, 0, -1, 0, 0);
edge.StartEncounter();
for (int j = 0; j < 3; j++) edge.Step(1, 0, 0, 0, 0);
Check(edge.Falling && !edge.CanRepair, "Floor removed beneath stationary player");
var channel = AtWheel();
channel.Step(.83f, -1, 0, 0, 0);
channel.ToggleHelm();
float held = channel.Heading;
for (int i = 0; i < 300; i++) channel.Step(1, 0, 0, 0, 0);
Check(channel.Heading == held, "Autopilot preserves exact heading over five minutes");

var layout = new Draft(Blueprint.Starter);
Check(layout.Current.Credits == 5600 && layout.Current.Power == 4 && layout.Current.Payload == 1125,
    "Base hull and starter bunk counted once");
Check(layout.Edit(4, Part.Drive, true) != null && layout.Current == Blueprint.Starter,
    "Mirror does not partially replace the fixed bay");
Check(layout.Edit(6, Part.Drive, false) == null && layout.Current.MaxSpeed == 30, "Drive fitted");
var installed = layout.Current;
Check(layout.Edit(7, Part.Lift, false) != null && layout.Current == installed, "Power deficit rejected");
Check(layout.Edit(10, Part.Generator, true) == null && layout.Current.Power == 11,
    "Mirrored generators on lower deck");
Check(layout.Edit(7, Part.Lift, false) == null && layout.Current.Climb == 17, "Lift fitted");
Check(layout.Edit(12, Part.Drive, false) != null && layout.Current.Credits == 850, "Credits cannot go negative");
string code = layout.Current.Code;
var loaded = new Draft(Blueprint.Starter);
Check(loaded.Load(code) == null && loaded.Current.Code == code && loaded.Current[11] == Part.Generator,
    "Both decks survive round trip");
foreach (string invalid in new[] {null, "", "SR2-" + code.Substring(4), code + "!", "SR1-" + new string('?', 14),
                                  "SR1-.....F........", "SR1-DDDDD.DDDDDDDD"})
    if (loaded.Load(invalid) == null || loaded.Current.Code != code) throw new Exception("Bad import mutated plan");
Check(loaded.Undo() && loaded.Current == Blueprint.Starter && loaded.Redo() && loaded.Current.Code == code,
    "Undo and redo across import");
Check(loaded.Undo() && loaded.Edit(0, Part.Empty, false) == null && !loaded.Redo() && loaded.Current.Credits == 6000,
    "Branch after undo clears redo and refunds bunk");
var greens = new Draft(Blueprint.Starter);
greens.Edit(2, Part.Fern, true);
greens.Edit(6, Part.Fern, true);
Check(greens.Current.Decor == 0 && greens.Current.Credits == 5600 && greens.Edit(1, Part.Fern, false) != null,
    "Decor has independent budget");
var cargo = new Draft(Blueprint.Starter);
cargo.Edit(6, Part.Generator, true);
cargo.Edit(8, Part.Generator, true);
Check(cargo.Edit(1, Part.Generator, false) != null && cargo.Current.Payload == 205, "Payload enforced even with funds");
Check(cargo.Edit(-1, Part.Fern, false) != null && cargo.Edit(14, Part.Lift, false) != null &&
    cargo.Edit(0, (Part)99, false) != null, "Invalid cells and module types rejected");

var custom = new FlightModel(layout.Current);
Check(custom.SwitchDeck() && custom.Lower && !custom.ToggleHelm(), "Aft deck transfer");
custom.Step(1, 1, 0, 0, 0);
Check(custom.X < .86f, "Lower generator blocks movement");
custom.Step(.25f, -1, 0, 0, 0);
custom.Step(1, 0, 1, 0, 0);
Check(custom.Z < FlightModel.LowerEnd && !custom.SwitchDeck(), "Lower bulkhead and ladder distance");
custom.Step(1, 0, -1, 0, 0);
Check(custom.SwitchDeck() && !custom.Lower, "Ladder return");
for (int i = 0; i < 3; ++i) custom.Step(1, 0, 1, 0, 0);
Check(custom.ToggleHelm() && !custom.SwitchDeck(), "Central path stays clear");
for (int i = 0; i < 4; ++i) custom.Step(1, 0, 1, 1, 0);
Check(custom.Speed == 30 && Math.Abs(custom.Altitude - 1008) < .05f, "Drive and lift change actual flight");
custom.StartEncounter();
for (int i = 0; i < 3; ++i) custom.Step(1, 0, 0, 0, 0);
Check(custom.Repair() && custom.Layout.Code == code, "Repair preserves layout");

// Phase 3: exercise the same timed impact and recovery path used in Play mode.
static void Hit(FlightModel model, int id)
{
    if (!model.SelectSection(id) || !model.StartEncounter()) throw new Exception($"Cannot hit {id}");
    for (int i = 0; i < 3; ++i) model.Step(1, 0, 0, 0, 0);
    if (!model.Broken(id)) throw new Exception($"Missed section {id}");
}

var hull = new FlightModel();
Check(!hull.SelectSection(-1) && !hull.SelectSection(14) && hull.Selected == Blueprint.Table,
    "Invalid selection leaves galley selected");
Check(hull.StartEncounter() && !hull.SelectSection(0) && hull.Selected == Blueprint.Table,
    "Cannot redirect a pending impact");
for (int i = 0; i < 3; ++i) hull.Step(1, 0, 0, 0, 0);
float nearWind = hull.WindExposure(out float side);
Check(side > 0 && nearWind > 0 && hull.SwitchDeck() && hull.WindExposure(out _) < nearWind,
    "Starboard wind is muffled below");
hull.CycleSection();
Check(hull.Selected == Blueprint.MainSlots && hull.SwitchDeck(), "Cycle stays on the current deck");
for (int i = 0; i < Blueprint.Count; i++)
{
    if (Sections.At(Blueprint.X(i), Blueprint.Z(i), Sections.IsLower(i)) != i)
        throw new Exception("Mismatched section and slot");
    if (i != Blueprint.Table) Hit(hull, i);
    if (hull.StartEncounter()) throw new Exception("Duplicate damage");
}
Check(hull.DamageCount == 14 && hull.DamageMask == (1 << 14) - 1, "Independent damage across all 14 sections");
Check(hull.SwitchDeck() && hull.SwitchDeck() && !hull.OverGap, "Ladder remains accessible");
for (int i = 0; i < 3; i++) hull.Step(1, 0, 1, 0, 0);
Check(hull.ToggleHelm() && !hull.Falling, "Intact central spine reaches helm with every side missing");
for (int i = Blueprint.Count - 1; i >= 0; --i)
{
    if (!hull.SelectSection(i) || !hull.Repair() || hull.DamageCount != i || hull.Repair())
        throw new Exception("Section restore changed another slot");
}
Check(hull.DamageMask == 0 && hull.WindExposure(out _) == 0 && !hull.Breached, "Final repair seals cabin");

var port = new FlightModel();
Hit(port, 0);
Check(port.WindExposure(out side) > 0 && side < 0, "Port opening pans left");
port.Step(.26f, -1, 0, 0, 0);
Check(port.X < -.85f && !port.Falling && !port.Repair(), "Cannot restore a bunk onto the player");
port.Step(.05f, -1, 0, 0, 0);
Check(port.Falling && !port.StartEncounter() && !port.SwitchDeck(), "Port floor is missing");
port.Step(.72f, 0, 0, 0, 0);
Check(port.Lower && !port.Falling && port.Repair(), "Intact lower deck catches fall and allows overhead repair");
var stacked = new FlightModel();
Hit(stacked, 11);
Hit(stacked, 1);
stacked.Step(.5f, 1, 0, 0, 0);
stacked.Step(.65f, 0, 0, 0, 0);
Check(stacked.Falling && !stacked.Lower, "Aligned openings fall through both levels");
stacked.Step(.6f, 0, 0, 0, 0);
Check(!stacked.Falling && !stacked.Lower && stacked.X == 0 && stacked.DamageCount == 2,
    "Recovery returns to the safe aisle without repairing holes");
var below = new FlightModel();
below.SwitchDeck();
below.Step(.5f, 1, 0, 0, 0);
Hit(below, 11);
Check(below.Falling && !below.CanRepair, "Stationary player falls when the lower floor breaks");
var landing = new FlightModel(layout.Current);
Hit(landing, 1);
landing.Step(.5f, 1, 0, 0, 0);
landing.Step(.6f, 0, 0, 0, 0);
Check(landing.Lower && landing.X == 0 && !landing.Falling, "Occupied landing redirects to clear lower aisle");

var engines = new FlightModel(layout.Current);
for (int i = 0; i < 3; ++i) engines.Step(1, 0, 1, 0, 0);
engines.ToggleHelm();
for (int i = 0; i < 4; ++i) engines.Step(1, 0, 1, 0, 0);
Hit(engines, 10);
Check(engines.MaxSpeed == 30 && engines.Climb == 17 && engines.Offline == 0,
    "Redundant generator covers lost generation");
Hit(engines, 11);
Check(engines.Speed == 30 && engines.Climb == 14 && engines.Offline == 1 && engines.Powered(6)
    && !engines.Powered(7), "Shortage sheds the later module");
Hit(engines, 6);
Check(engines.Speed == 26 && engines.Climb == 17 && engines.Offline == 0,
    "Destroyed drive caps cruise speed and releases power to the surviving lift");
Check(engines.Repair() && engines.Offline == 1 && engines.MaxSpeed == 30,
    "Reconnecting the drive restores slot priority");
Check(engines.SelectSection(10) && engines.Repair() && engines.Offline == 0 && engines.Climb == 17
    && engines.Layout.Code == code, "Generator repair reactivates the lift without editing the blueprint");
Hit(engines, 7);
Check(engines.Climb == 14 && engines.Repair() && engines.Climb == 17, "Lift bonus follows its section");

var quick = new FlightModel();
Hit(quick, Blueprint.Table);
quick.CycleSection();
Check(quick.StartEncounter() && quick.LastImpact == Blueprint.Table && quick.ImpactSection == 6,
    "Next approach leaves previous debris on the correct side");
quick.Step(.5f, 0, 0, 0, 0);
Check(Math.Abs(quick.DebrisAge - .5f) < .001f && !quick.Repair(), "Debris outlives its flyby");
Check(Sections.At(1, FlightModel.LowerEnd, true) == -1 &&
    Sections.At(FlightModel.BayStart, 0, false) == -1, "Section lookup respects bulkhead and aisle");
