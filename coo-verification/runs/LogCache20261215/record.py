from note import *
from hashlib import sha256
for name in ['release','reviewed']:
 assert len(records(name))==323 and set(records(name).values())=={'Passed'}
assert (p/'release-save-compatibility.json').is_file()
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
record(['before','after','continued'],(p/'proofnote.txt').read_text()+'''
With the pack open, **Put in hollow log east** now appears on the haft. Back kept it and the clock. Using the row put that same haft in the log at 2140. The log then showed all three items. A step west removed the option from the carried book I inspected. A step back east and a fresh Continue at 2160 preserved the contents. Taking the haft at 2170 returned only 7519. The book check shows a refreshed menu. Retained choices and hidden objects were tested separately in Unity.

## Where the shortcut belongs

Open and the pack share physical reach. The pack checks visible ground objects in the eight neighboring cells and gives a direction for each accessible destination. Underfoot storage, held camp fixtures, cargo and deliveries keep their own rules. Only a deliberate deposit gains this reach. A nearby box is not an automatic supply for processing, fire or traps.

The selection records the pack, actor, destination, cells and contents list. If access changes before payment, the haft stays with the traveler. An independent review caught a case where the rejection could reveal a repair fault after a case disappeared from view. The command now checks access before it asks about repair. A second review checked the correction. Independent recorded-play review confirmed the comparison and the limit of the book check.

## Coverage

* All 41 container blueprints covered as placed in the tests. Twenty-five accept an ordinary deposit in an accessible state, including the repaired Peat Works case. Eleven closed, special or ineligible examples offer no new ordinary row. Five delivery fixtures retain their own permissions. These fixtures do not establish access to every authored installation in a live town.
* Two baskets with separate directions, a full basket with room in a compatible stack, an unrepaired case, a hidden fault, late movement, replacement, locks, reservations and lost visibility are covered. A failed commit restores the item and leaves the independent change in place.
* Initially 33 of 47 cases failed. The first fix passed 134 of 135. The remaining positive fixture needed the case repaired. Final focused runs passed 323 of 323 twice, the second with an explicit assertion that a hidden destination stays hidden on rollback. Those runs overlap.
* Private GameBootstrap on Apple M5 with Unity 6000.3.4f1. The private build took 19.1 seconds with four warnings and zero errors. A separate Continue and resave on an isolated copy of the player's save retained tick 24337, location, 11/43 HP, 705 drams, 32 inventory entries and tracked effects. Four original files matched their starting hashes. No public build, full regression or performance benchmark.

A good follow-up for other solid objects is to try the same interaction from an item while standing beside the object. Testing only the object's menu missed this gap.
''',
'**December 15 • Store from the pack.** In Sodden, C and the selected haft each stored that exact haft in the hollow log east at 2140. Fresh Continue at 2160 kept the two original items and the haft. Only the haft came back at 2170. All 323 focused checks passed on both final runs. Private player only.',
'**December 15 • Using a found cache.** A deliberate pack deposit can target an accessible visible neighbor by direction, using the same physical reach as Open. Recheck access before revealing any repair problem and through commit. Keep automatic material draws, personal fittings and cargo permissions separate.',
'**December 15 • A place to leave a spare.** A traveler can cache a carried item in a visible hollow log from either side of the interaction. The same shortcut covers ordinary accessible storage. A cache does not become a freight or automatic supply point.',
'From the same Sodden outing at (47,4), examine the reeds immediately north and south. Compare what the ground and a carried tool offer with another visible plant. Is there a supported use for what the traveler sees? Check existing materials and consumers before inventing any new yield.',
'Leave a spare item in a hollow log',
'The solid log accepted Store from pack, but the selected item had no matching choice. Both now reach the same storage for free. The direction disappears out of reach. All 41 container blueprints checked under test conditions.')
