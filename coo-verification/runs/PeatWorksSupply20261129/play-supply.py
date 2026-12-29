"""Run matched Peat Works branches in an owned private native save."""
import argparse
import json
from pathlib import Path

from helpers import archive, enter_game, keys, snap, stop
from play_helpers import ROOT, call

ZONE = "Overworld.17.7.0"
SOURCE = ROOT.with_name("PeatWorksOpenedCrossing20261129") / "archives/SouthApproachCleared/receipt.json"
RESSA = "17836"
RIG = "15864"
FREIGHT_BOX = "17872"
CARGO = "17865"
FLASK = "9873"
EAST_POOL = "17833"
MAIN_POOL = "16178"
WEST = (52, 3)
EAST = (53, 3)
PAD = (54, 5)
BOOK_FROM = (54, 4)
WAIT_FROM = (56, 4)
PICKUP = (41, 2)
DIRECTIONS = {
    (-1, 0): "LeftArrow", (1, 0): "RightArrow", (0, -1): "UpArrow", (0, 1): "DownArrow",
    (-1, -1): "Y", (1, -1): "U", (-1, 1): "B", (1, 1): "N", (0, 0): "Period",
}


def require(assertion, details):
    if not assertion:
        raise RuntimeError(details)


def state(label=None):
    return call("supply-state", label)


def current():
    return call("current")


def position():
    here = current()
    return here["x"], here["y"]


def back_out():
    for _ in range(5):
        if current()["mode"] == "Normal":
            return
        keys("Escape")
    raise RuntimeError(("Could not close the owned game menu", current()))


def move(destination):
    back_out()
    here = position()
    if here == destination:
        return
    jump = (destination[0] - here[0], destination[1] - here[1])
    require(jump in DIRECTIONS and jump != (0, 0), (here, destination))
    keys(DIRECTIONS[jump])
    require(position() == destination, ("Ordinary step stopped", here, destination, current()))


def cursor_step(start, end):
    count = end - start
    if count:
        keys(*(["DownArrow" if count > 0 else "UpArrow"] * abs(count)))


def choose(menu, predicate, label=None):
    matches = [(index, row) for index, row in enumerate(menu["rows"]) if predicate(row) and not row["IsDisabled"]]
    require(menu["open"] and len(matches) == 1, ("Expected one usable menu row", menu))
    index, row = matches[0]
    cursor_step(menu["cursor"], index)
    highlighted = call("world-actions", f"{label}-row" if label else None)
    require(highlighted["cursor"] == index and highlighted["selected"] == row["display"], (row, highlighted))
    if label:
        snap(label)
    keys("Enter")
    return row


def world_menu(destination, owner=None, label=None):
    back_out()
    here = position()
    jump = (destination[0] - here[0], destination[1] - here[1])
    require(jump in DIRECTIONS, (here, destination))
    keys("C", DIRECTIONS[jump])
    menu = call("world-actions", label)
    require(menu["open"], (destination, menu))
    if owner is None or menu["target"] == owner:
        return menu
    exact = f"PickTarget:{owner}"
    if not menu["picker"]:
        choose(menu, lambda row: row["Command"] == "PickCell")
        menu = call("world-actions", f"{label}-picker" if label else None)
    choose(menu, lambda row: row["Command"] == exact)
    menu = call("world-actions", f"{label}-exact" if label else None)
    require(menu["target"] == owner, (owner, menu))
    return menu


def pack_action(item, predicate, label):
    back_out()
    keys("I")
    panel = call("pack-cursor")
    for _ in range(8):
        if panel["panel"] == 1:
            break
        keys("Tab")
        panel = call("pack-cursor")
    require(panel["panel"] == 1, panel)
    indexes = [i for i, row in enumerate(panel["rows"]) if row["id"]]
    selected = next((i for i in indexes if panel["rows"][i]["id"] == item), None)
    require(selected is not None and panel["cursor"] in indexes, (item, panel))
    cursor_step(indexes.index(panel["cursor"]), indexes.index(selected))
    keys("Enter")
    popup = call("pack-cursor", label)
    if not popup["actions"] and popup["rows"][popup["cursor"]]["id"] == item:
        keys("Enter")
        popup = call("pack-cursor", label + "-retry")
    matches = [i for i, row in enumerate(popup["actions"] or ()) if predicate(row)]
    require(len(matches) == 1, (item, popup))
    cursor_step(popup["popupCursor"], matches[0])
    keys("Enter")
    back_out()


def volume_at(observation, point, owner=None):
    tile = next((tile for tile in observation["northBend"] if (tile["x"], tile["y"]) == point), None)
    require(tile is not None, (point, observation))
    owners = [entity for entity in tile["occupants"] if entity["volume"] is not None and (owner is None or entity["ID"] == owner)]
    require(len(owners) <= 1, (point, owners))
    return owners[0]["volume"] if owners else None


def box_at(observation, point):
    matches = [box for box in observation["boxes"] if box["at"] == list(point)]
    require(len(matches) == 1, (point, matches))
    return matches[0]


def stored_flask(observation):
    box = box_at(observation, PAD)
    contents = box["contents"]
    require(len(contents) == 1 and contents[0]["ID"] == FLASK and contents[0]["custodian"] == box["ID"], box)
    return contents[0]


def matching_start(observation):
    require(observation["order"] is None and observation["buyer"]["ID"] == RESSA
            and observation["buyer"]["ready"] and observation["buyer"]["at"] == [55, 5]
            and observation["rig"]["ID"] == RIG and not observation["rig"]["repaired"], observation)
    require(observation["plan"]["box"] == FREIGHT_BOX and observation["plan"]["loading"] == list(PICKUP)
            and box_at(observation, (40, 3))["contents"][0]["ID"] == CARGO, observation)
    require(observation["activeZone"] == ZONE and observation["purse"] == 0
            and volume_at(observation, EAST, EAST_POOL) == 12 and volume_at(observation, (34, 8), MAIN_POOL) == 60, observation)


def continue_from(receipt_path, label):
    receipt = json.loads(receipt_path.read_text())
    enter_game(Path(receipt["archive"]), receipt["files"], ZONE, label)


def save_checkpoint(name, label, tick):
    back_out()
    keys("F5")
    return archive(name, f"{label}-fork.json", tick)


def setup(allow_box, name):
    label = "setup"
    continue_from(SOURCE, label)
    before = state("setup-00-untouched-checkpoint")
    matching_start(before)
    require(before["tick"] == 5260 and volume_at(before, WEST) is None, before)
    flask = next(item for item in before["pack"] if item["ID"] == FLASK)
    require(flask["volume"] == 4 and flask["capacity"] == 12 and flask["liquid"] == "bog-mire", flask)
    carried = [item for item in before["pack"] if item["BlueprintName"] == "CampBox"]
    if carried:
        require(len(carried) == 1, carried)
        supply_id = carried[0]["ID"]
    elif allow_box:
        supplied = call("supply-controlled-box", "setup-01-test-supplied-box")
        supply_id = supplied["ID"]
        print(supplied["source"], flush=True)
    else:
        raise RuntimeError("This save has one earned freight box. Add a second ordinarily or opt in with --supply-box.")

    move(BOOK_FROM)
    at_pad = state("setup-02-dry-supply-pad")
    reasons = next(pad["reasons"] for pad in at_pad["padChecks"] if (pad["x"], pad["y"]) == PAD)
    require(not reasons, (PAD, reasons))
    menu = world_menu(PAD, label="setup-03-place-supply-box")
    choose(menu, lambda row: row["Command"].startswith("SetDown|") and row["Command"].endswith(f"|{supply_id}"),
           "01-place-the-supply-box")
    placed = state("setup-04-installed-supply-box")
    require(box_at(placed, PAD)["ID"] == supply_id and box_at(placed, PAD)["contents"] == [], placed)

    move((53, 4))
    menu = world_menu(WEST, label="setup-05-pour-the-four-remaining-mire")
    pour = lambda row: row["Command"].startswith("PourLiquidVessel|bog-mire|4|") and row["Command"].endswith("|52|3")
    if not any(pour(row) for row in menu["rows"]):
        choose(menu, lambda row: row["display"].lower().startswith("pour") and ">>" in row["display"])
        menu = call("world-actions", "setup-05-pour-choices")
    choose(menu, pour)
    wet = state("setup-06-west-pool-rewet")
    require(volume_at(wet, WEST) == 4 and volume_at(wet, EAST, EAST_POOL) == 12, wet)
    require(next(item for item in wet["pack"] if item["ID"] == FLASK)["volume"] == 0, wet)

    move(BOOK_FROM)
    pack_action(FLASK, lambda row: row["command"] == "put_container" and "camp box" in row["display"].lower(),
                "setup-07-store-empty-flask")
    matched = state()
    for _ in range(32):
        if matched["buyer"]["at"] == [55, 5] and matched["buyer"]["ready"]:
            break
        keys("Period")
        matched = state()
    matched = state("setup-08-matched")
    matching_start(matched)
    require(stored_flask(matched)["volume"] == 0 and volume_at(matched, WEST) == 4, matched)
    require(matched["actualRoutes"]["outward"] and matched["actualRoutes"]["returnFromLoading"], matched)
    require(list(EAST) not in matched["actualRoutes"]["outward"] and list(WEST) not in matched["actualRoutes"]["outward"], matched)
    result = save_checkpoint(name, label, matched["tick"])
    print("Matched setup:", result["archive"], flush=True)


def branch(branch_name, setup_name, stride, limit, finish):
    treated = branch_name == "authorized"
    continue_from(ROOT / "archives" / setup_name / "receipt.json", branch_name)
    initial = state(f"{branch_name}-00-matched-continued")
    matching_start(initial)
    require(initial["player"] == list(BOOK_FROM) and stored_flask(initial)["volume"] == 0
            and volume_at(initial, WEST) == 4, initial)

    menu = world_menu((55, 5), RESSA, f"{branch_name}-01-ordinary-offer")
    choose(menu, lambda row: row["Command"].startswith("PeatClayBook|"), f"{branch_name}-01-book-the-paid-trip")
    booked = state(f"{branch_name}-02-booked")
    require(booked["order"]["phase"] == "AwaitingPickup" and booked["order"]["cargo"] == CARGO
            and booked["order"]["Escrow"] == 16 and booked["order"]["Payout"] == 0
            and booked["purse"] == initial["purse"], booked)

    supply = box_at(booked, PAD)
    menu = world_menu(PAD, supply["ID"], f"{branch_name}-03-box-permission")
    authorization = lambda row: (row.get("Name") == "AuthorizePeatRouteSupply"
                                 and row["Command"].startswith("PeatRouteSupply|")
                                 and "12 units" in row["display"].lower()
                                 and row["Command"].split("|")[3] == EAST_POOL)
    if treated:
        choose(menu, authorization, "authorized-02-choose-the-native-twelve-unit-pool")
        assigned = state("authorized-04-assigned")
        require(assigned["tick"] == booked["tick"] and assigned["order"]["supplyBox"] == supply["ID"]
                and assigned["order"]["supplyPool"] == EAST_POOL and assigned["order"]["supplyVessel"] == FLASK, assigned)
    else:
        require(any(authorization(row) and not row["IsDisabled"] for row in menu["rows"]), menu)
        back_out()
        assigned = booked

    move((55, 4))
    crossed_approach = state(f"{branch_name}-04-first-step-away")
    move(WAIT_FROM)
    start = state(f"{branch_name}-05-wait-off-the-route")
    nodes = [booked, assigned, crossed_approach, start]
    path_log = ROOT / f"{branch_name}-action-trail.jsonl"
    with path_log.open("w") as trail:
        def capture(node):
            trail.write(json.dumps(node, separators=(",", ":")) + "\n")
            trail.flush()
        for node in nodes:
            capture(node)
        first_pickup = False
        first_fill = False
        for action in range(0, limit, stride):
            keys(*(["Period"] * min(stride, limit - action)))
            node = state()
            nodes.append(node)
            capture(node)
            require(node["player"] == list(WAIT_FROM) and node["activeZone"] == ZONE and node["hp"] == initial["hp"]
                    and node["purse"] == initial["purse"] and node["order"] is not None, node)
            require(volume_at(node, WEST) == 4 and volume_at(node, (34, 8), MAIN_POOL) == 60, node)
            phase = node["order"]["phase"]
            if stored_flask(node)["volume"] > 0 and not first_fill:
                first_fill = True
                if treated:
                    state("authorized-06-draw-committed")
                    snap("authorized-03-ressa-opens-the-crossing")
            if phase == "Returning" and not first_pickup:
                first_pickup = True
                require(CARGO in {item["ID"] for item in node["buyer"]["pack"]}, node)
                state(f"{branch_name}-07-exact-clay-picked-up")
            if phase == "Delivered":
                break
            require(phase in ("AwaitingPickup", "Returning"), node)
        else:
            raise RuntimeError(("Ressa has not finished the paid walk", nodes[-1]))
    final = state(f"{branch_name}-08-delivered")
    require(final["buyer"]["at"] == [55, 5] and final["order"]["Payout"] == 16, final)
    require({CARGO, final["order"]["stock"]} <= {item["ID"] for item in final["buyer"]["pack"]}, final)
    if treated:
        require(stored_flask(final)["volume"] == 12 and stored_flask(final)["liquid"] == "bog-mire"
                and volume_at(final, EAST) is None, final)
        if stride == 1:
            require(any(node["buyer"]["at"] == list(EAST) and node["order"]["phase"] == "Returning"
                        and CARGO in {item["ID"] for item in node["buyer"]["pack"]} for node in nodes),
                    "The action trail did not show the loaded crossing.")
    else:
        require(stored_flask(final)["volume"] == 0 and volume_at(final, EAST, EAST_POOL) == 12, final)
        require(not any(node["buyer"]["at"] in [list(EAST), list(WEST)] for node in nodes),
                "The ordinary branch entered one of the wet squares.")
    if finish:
        complete(branch_name, final)
    print(f"{branch_name}: {len(nodes)} movement samples. Trail: {path_log}", flush=True)


def complete(label, delivered):
    menu = world_menu((55, 5), RESSA)
    choose(menu, lambda row: row["Command"].startswith("PeatClayPayout|"), f"{label}-04-claim-the-same-payment")
    paid = state(f"{label}-09-paid-once")
    require(paid["purse"] == delivered["purse"] + 16 and paid["order"]["Payout"] == 0, paid)
    menu = world_menu((55, 5), RESSA)
    choose(menu, lambda row: row["Command"].startswith("PeatClayHandover|"))
    handed = state(f"{label}-10-same-two-measures-handed-over")
    sale_items = {CARGO, delivered["order"]["stock"]}
    require(sale_items <= {item["ID"] for item in handed["pack"]}, handed)
    menu = world_menu((56, 5), RIG)
    choose(menu, lambda row: row["Command"] == "RepairObject", f"{label}-05-repair-the-original-rig")
    repaired = state(f"{label}-11-rig-repaired")
    require(repaired["rig"]["repaired"] and repaired["purse"] == paid["purse"]
            and not (sale_items & {item["ID"] for item in repaired["pack"]}), repaired)
    result = save_checkpoint(f"{label.capitalize()}Repaired", label, repaired["tick"])
    stop(f"{label}-before-restart")
    restart = f"{label}-restart"
    enter_game(Path(result["archive"]), result["files"], ZONE, restart)
    restored = state(f"{label}-12-continue-proof")
    require(restored["tick"] == repaired["tick"] and restored["rig"] == repaired["rig"]
            and restored["purse"] == repaired["purse"] and stored_flask(restored) == stored_flask(repaired)
            and volume_at(restored, EAST, EAST_POOL) == volume_at(repaired, EAST, EAST_POOL)
            and volume_at(restored, WEST) == 4 and volume_at(restored, (34, 8), MAIN_POOL) == 60, restored)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("stage", choices=("setup", "baseline", "authorized", "all"))
    parser.add_argument("--supply-box", action="store_true", help="Supply one ordinary empty CampBox in the private setup only")
    parser.add_argument("--setup-archive", default="MatchedNorthShed")
    parser.add_argument("--stride", type=int, default=1, help="Record every N ordinary wait actions")
    parser.add_argument("--action-limit", type=int, default=100)
    parser.add_argument("--finish", action="store_true", help="Claim the 16 drams, repair the rig, save and restart")
    args = parser.parse_args()
    require(1 <= args.stride <= 6 and args.action_limit > 0, "Stride must be 1–6 and action limit positive")

    before = call("final-environment", f"{args.stage}-environment-before")
    require(not before["playing"] and not before["changing"] and before["saveRoot"] is None and not before["sceneDirty"], before)
    try:
        if args.stage in ("setup", "all"):
            setup(args.supply_box, args.setup_archive)
            stop("setup-done")
        if args.stage in ("baseline", "all"):
            branch("baseline", args.setup_archive, args.stride, args.action_limit, args.finish)
            stop("baseline-done")
        if args.stage in ("authorized", "all"):
            branch("authorized", args.setup_archive, args.stride, args.action_limit, args.finish)
            stop("authorized-done")
    finally:
        stop(f"{args.stage}-cleanup")
        after = call("final-environment", f"{args.stage}-environment-after")
        require(before == after, (before, after))


if __name__ == "__main__":
    main()
