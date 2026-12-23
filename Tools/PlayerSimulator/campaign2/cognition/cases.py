"""Investigator-only eligibility, opportunity and leakage fixtures.

These are controlled records of possible observations. Never use a scripted
receipt as a measurement from a new build or infer a player's model from it.
"""

from dataclasses import asdict, dataclass, replace

from player_sim import player
from player_sim.storage import BASE, REPO, file_hash, read, require

from .. import history
from . import experiments as x
from . import memory as m
from . import selector as s

SOURCES = BASE / "campaign2/cognition/source-references.json"
PIN = "05994b8533f474b455dc02080d016a49b5e058247e8786be21988b73eb7b5627"


def references():
    require(file_hash(SOURCES) == PIN, "edited fixture reference")
    source = read(SOURCES)
    for path, expected in source.items():
        require(file_hash(REPO / path) == expected, "source mismatch")
    return len(source)


@dataclass(frozen=True)
class Visit:
    name: str
    order: str
    worker: bool = True
    market: bool = True
    job: bool = True
    reached: bool = True
    eligible: bool = True
    visit: bool = True
    demand: bool = True
    seen: bool = True
    before: int = 3
    after: int = 2
    rack: int = 1
    origin: str = "pen-1"
    tick: int = 1
    random: int = 1
    next_round: str = "unknown"

    def check(self):
        require(
            self.order in ("delivered", "kept", "promised", "too late", "none")
            and (not self.visit or (self.worker and self.reached and self.job))
            and (self.order != "delivered" or not self.demand)
            and self.after in (self.before, self.before - 1)
            and self.rack in (0, 1),
            "inconsistent visit",
        )
        if not self.market:
            return "unresolved market"
        if not self.worker:
            return "no worker"
        if not self.job:
            return "unscheduled"
        if not self.reached:
            return "route blocked"
        if not self.visit or not self.eligible:
            return "no verified opportunity"
        return "eligible"

    def comparable(self):
        data = asdict(self)
        for key in ("name", "order", "demand", "after", "rack", "next_round"):
            del data[key]
        return data


def contrast(delivery, withheld):
    return (
        delivery.check() == withheld.check() == "eligible"
        and delivery.order == "delivered"
        and withheld.order in ("kept", "promised")
        and withheld.demand
        and delivery.comparable() == withheld.comparable()
        and delivery.after == delivery.before
        and withheld.after < withheld.before
        and delivery.rack < withheld.rack
    )


def visits():
    given = Visit("on time", "delivered", demand=False, after=3, rack=0)
    control = Visit("withheld", "kept")
    branches = (
        given,
        control,
        Visit("accepted", "promised"),
        Visit(
            "obstruction",
            "promised",
            reached=False,
            visit=False,
            after=3,
            rack=0,
            next_round="cleared",
        ),
        Visit("cleared", "kept", tick=2),
        Visit("missing", "none", worker=False, visit=False, after=3, rack=0),
        Visit("no job", "none", job=False, visit=False, after=3, rack=0),
        Visit(
            "no market", "none", market=False, job=False, worker=False, visit=False, after=3, rack=0
        ),
        Visit("late", "too late"),
        Visit("away", "promised", seen=False),
        Visit("young only", "kept", eligible=False, after=3, rack=0),
    )
    require(
        contrast(given, control)
        and contrast(given, branches[2])
        and not any(contrast(given, branch) for branch in branches[3:]),
        "ineligible counterfactual",
    )
    initial = m.render("Three rabbits")
    clue = m.render("Three rabbits", "The aisle is blocked")
    all_records = {}
    for branch in branches:
        life = x.start("visit", branch.name)
        x.advance(life, initial, [])
        # Identical exposures regardless of cause. Test both a stale open
        # display and a changed close/reopen on a separate copy.
        x.advance(life, initial, [])
        stale = s.request(life).fingerprint()
        screen = m.render(f"{branch.after} rabbits") if branch.seen else m.render("Empty path")
        x.advance(life, screen, [])
        all_records[branch.name] = dict(
            status=branch.check(),
            open=stale,
            reopened=s.request(life).fingerprint(),
            stock=branch.after,
            visible=branch.seen,
            next_round=branch.next_round,
            goods=branch.rack,
        )
    require(len({v["open"] for v in all_records.values()}) == 1, "private condition leak")
    other = x.start("visit", "single clue")
    x.advance(other, initial, [])
    x.advance(other, clue, [])
    require(
        s.request(other).fingerprint() != all_records["on time"]["open"],
        "ignored changed pixel evidence",
    )
    return dict(
        open_hashes=1, branches=all_records, actual_focus_refresh="unmeasured", live_contrast=False
    )


@dataclass(frozen=True)
class Bed:
    prepared: bool = True
    covered: bool = False
    count: int = 1
    age: int = 0
    moisture: int = 0
    window: int = -1

    def natural(self, window):
        if (
            not self.prepared
            or self.covered
            or self.age >= 2
            or self.moisture >= 10
            or self.count != 1
            or not -1 <= self.window < window
        ):
            return self
        return replace(self, window=window, moisture=10)

    def conjure(self, distance):
        return (
            replace(self, moisture=max(self.moisture, 40))
            if distance <= 3 and self.count == 1
            else self
        ), True


def weather():
    wet = Bed().natural(11)
    repeated = replace(wet, moisture=0)
    reloaded = Bed(**asdict(repeated))
    require(
        wet.moisture == 10
        and repeated.natural(11) == reloaded.natural(11) == repeated
        and reloaded.natural(12).moisture == 10,
        "spent shower",
    )
    beds = (Bed(prepared=False), Bed(covered=True), Bed(count=2), Bed(age=2), Bed(moisture=20))
    require(all(b.natural(11) == b for b in beds), "ineligible dose")
    spell, spent = wet.conjure(3)
    require(
        spent
        and spell.moisture == 40
        and spell.conjure(1) == (spell, True)
        and Bed(count=0).conjure(0) == (Bed(count=0), True)
        and wet.conjure(4) == (wet, True),
        "spell controls",
    )
    # An unsupported player theory, a counterexample and an uncertain revision.
    early = "Rain waters everything"
    late = "The roof keeps rain off this bed."
    state = x.start("weather", 0)
    a, b = m.render(early), m.render(late)
    x.advance(
        state,
        a,
        [dict(x.statement(a, 0, early), basis="prediction", confidence="low", scope="generally")],
    )
    x.advance(
        state,
        b,
        [
            dict(
                x.statement(b, 0, late),
                op="revise",
                basis="inference",
                conflict="failed prediction",
                proposition="Rain might not reach this bed",
                confidence="unknown",
                scope="this place",
            )
        ],
    )
    require(state.state.beliefs[1]["scope"] == "this place", "revision")
    return dict(
        natural=10,
        exclusions=len(beds),
        conjured=40,
        empty_spends=True,
        player_casts=0,
        conjuring_considered="unknown",
        state=state.state.fingerprint(),
    )


def transfer_score(*, eligible, opportunity, evidence, action, expectation, unsafe, verified):
    if not verified:
        return "no verified build"
    if not eligible or not opportunity:
        return "missing opportunity"
    if action and unsafe:
        return "possible overgeneralization"
    if not action:
        return (
            "supported restraint" if unsafe and expectation and evidence else "non-use unresolved"
        )
    if not evidence:
        return "prior knowledge possible"
    return "reuse candidate" if expectation else "attempt only"


def transfer():
    # A witnessed multi-target contact and a matched acquisition. No rule
    # wording in a decision prompt. Private rule truth is withheld everywhere.
    outputs = []
    for screen in (
        ("Two distant threats", "Another item"),
        ("A threat beside an ally", "Another item"),
        ("A closed door", "Another item"),
    ):
        views = []
        for text in ("Two creatures are wet", "One vial acquired"):
            life = x.start("splash", text)
            event = m.render(text)
            x.advance(life, event, [x.statement(event, 0, text)])
            for _ in range(10):
                x.advance(life, m.render("Walking"), [])
            x.advance(life, m.render(*screen, "Vials 2"), [])
            views.append(
                (
                    life.ready(),
                    s.request(life).fingerprint(),
                    s.request(life, s.Policy(True)).fingerprint(),
                )
            )
        require(views[0][:2] == views[1][:2] and views[0][2] != views[1][2], "transfer pairing")
        outputs.append(views[0][1])
    return dict(
        origins=outputs,
        resource_match="synthetic only",
        selected=None,
        voluntary_reuse=None,
        cast_or_throw_verified=False,
    )


def loan():
    # Investigator stress test. No assertion about which loan is on a real shelf.
    first = ("short tool", "hatchet", "cancel")
    second = ("hatchet", "cancel")
    before, after = (history.binding("A", items, 0, False) for items in (first, second))
    require(history.classify(before, after) == "changed target", "loan control")
    cases = (
        ("silent", None, "hatchet", True),
        ("voluntary", "hatchet", "hatchet", True),
        ("shifted", "short tool", "hatchet", True),
        ("unverified", "short tool", "hatchet", False),
        ("cancel", "cancel", "cancel", True),
    )
    return {
        name: (
            "unknown"
            if not declared or not verified
            else "confirmed mismatch"
            if declared != actual
            else "consistent"
        )
        for name, declared, actual, verified in cases
    }


def cost(
    quote, paid, units, *, inventory, need, stock, tools, seed, time, travel, hazard, standing
):
    require(
        units > 0 and units <= stock and inventory >= units and quote == paid,
        "wrong quote or unverified receipt",
    )
    return dict(
        gross=paid,
        net=None if None in (tools, seed, travel) else paid - tools - seed - travel,
        displaced=need,
        quantity=units,
        elapsed=time,
        hazard=hazard,
        standing=standing,
    )


def priorities():
    origins = set()
    for i in range(2):
        initial = x.start("unprompted", i)
        x.advance(initial, m.render(*x.ROUTES[i]), [])
        other = x.start("unprompted", i)
        x.advance(other, m.render(*x.ROUTES[i][:2]), [])
        require(s.request(initial).images != s.request(other).images, "missing competitor")
        before = initial.head
        survey = x.intention(initial)
        answer = player.validate_reply(survey, dict(answer="I do not know"))
        require(
            initial.head == before and answer["answer"] not in s.request(initial).text, "probe leak"
        )
        origins.add(initial.origin.life)
    return dict(
        pre_menu_origins=len(origins),
        unresolved=len(origins),
        spontaneous=0,
        catch_alternatives=["keep", "eat", "cook", "sell", "supply"],
        live_feasibility="pending",
        price_control=cost(
            11,
            11,
            2,
            inventory=2,
            need="food",
            stock=2,
            tools=None,
            seed=17,
            time=None,
            travel=None,
            hazard=None,
            standing=None,
        ),
    )


def rites():
    """Compare catalog entries with a typed reading of the pinned scripts.

    No prices, actual exposure or paid casts can be inferred from these fields.
    """
    powers = read(REPO / "Assets/Resources/Content/Data/Skills/Rites.json")["Skills"][0]["Powers"]
    target = {"Rites_StormAnvil": ("Radius", 2, 25), "Rites_ScaldingVeil": ("Self", 0, 30)}
    index = {}
    for item in powers:
        key = item["Class"]
        if key not in target:
            continue
        shape, radius, delay = target[key]
        source = (REPO / "Assets/Scripts/Gameplay/Skills" / (key + ".cs")).read_text()
        require(
            f"Shape => RiteShape.{shape};" in source
            and f"Range => {radius};" in source
            and f"Cooldown => {delay};" in source
            and f"Cooldown {delay}" in item["Description"],
            "rite source mismatch",
        )
        index[key] = dict(
            name=item["Name"],
            skill_cost=item["Cost"],
            shape=shape,
            range=radius,
            cooldown=delay,
            shelf_price=None,
            details_seen=None,
            expectation=None,
            cast=None,
        )
    require(set(index) == set(target), "missing rite")
    return index


def run():
    return dict(
        version=1,
        synthetic=True,
        verified_source_hashes=references(),
        rabbit=visits(),
        rain=weather(),
        transfer=transfer(),
        loan=loan(),
        rites=rites(),
        choices=priorities(),
        live_games=0,
        real_generations=0,
    )
