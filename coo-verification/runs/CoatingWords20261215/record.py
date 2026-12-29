from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==12
assert list(records('veto-red').values()).count('Failed')==3
proof=records('proof')
assert len(proof)==353 and set(proof.values())=={'Passed'}
assert set(records('green'))|set(records('veto-red'))<=set(proof)
compat=json.loads((p/'release-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
log=(p/'final-play.log').read_text()
for term in ('final-spread-cancel (4300','final-spread-paid (4310','final-sticky-kept (4310','final-sticky-dry (4330','You coat yourself in honey.', 'You are no longer coated in honey.'):
 assert term in log,term
assert 'Traceback' not in log and 'ÍÍÍ' not in log and 'ÍÍÍ' in (p/'play.log').read_text()
record(['01-choice','02-coating','03-cleared'],'''# The comb and the world log · December 15

## Player decision

One harvested comb can be eaten or spent on a sticky coating. After choosing the latter, can the traveler tell who is sticky, what it costs and when it ends? The prior log called the player “the creature” after saying “covered in honey-covered.” Worse, declining payment late could still report a coating and its disappearance. Leaving the second line alone or merely changing the adjective would preserve false feedback.

Use the liquid noun for contact and removal, preserve the status adjective, and report a paid smear once with the recipient and consequences. Suppress only the pending instance through rollback. Report subsequent real changes according to current visibility. Unavailable liquid names become “liquid”. Nothing changes about stacking, timing, modifiers or saved fields.

## Private play

An older, controlled Workshop traveler had walked to a wild hive in the Spread and taken one honeycomb. Continue from that harvest at 4300, position (15,18), gave a choice of eating or smearing. Back kept comb 2738 and the same clock. Smearing used it at 4310, left 343/400 HP and gave one log message. F5 and fresh Continue retained the effect and the spent comb. After two waits it was gone, with one removal message recorded during tick 4320 and control back at 4330. The earlier alternative from this exact branch ate it and reached 346/400 instead. No combat comparison or other liquid is claimed in this walk.

The first F2 inspection also exposed a row of accented letters. The modern world log now draws the same two exact stored turn breaks as the sidebar. It retains row positions and never changes the raw entry or substitutes a line within longer prose. The matched replay shows the quiet rule in both log views. The lesson is to check the eventual reader as well as the event text.

## Verification

The first native run had 12 expected failures and 50 passes. A follow-up found three more failures covering reuse after refusal and both turn-break encodings. The final 353 focused cases passed. Coverage includes all 30 shipped definitions, uninitialized and unknown liquids, changing visibility, both sticky supplies, self and named recipients, independent observations on rollback, real subsequent expiry, F2 and near-matching text. The bounded reviews challenged staging, effect reuse and whole-entry matching, then checked the revised source and recorded play.

The isolated traveler copy continued and saved at 24337, 11/43 HP with the same position, currency, 32 inventory records and tracked effect data. Four original slot hashes matched. Private Apple silicon player with scripted key input, 1280 × 800 menu captures. No public package, full regression, performance measurement or Intel execution. Local receipts in `~/coo-verification/runs/CoatingWords20261215` include red.xml, veto-red.xml, proof.xml, final-play.log and release-save-compatibility.json. The original alternative is in WildHarvest20261215.
''','''## December 15 · A single coating report

One harvested comb pays once and identifies who is coated. Continue retained it and two waits cleared it. F2 draws the proper turn breaks. All 353 focused cases passed. Private player and isolated traveler copy only. Next compare the sheltered and open sand beside the Beating cistern.''',
'''## December 15 · Liquid contact

Use adjectives for status labels and material names for contact. A reversible inventory operation reports the recipient only on commit. Later changes use current visibility. No change to material behavior or machine acceptance.''',
'''## December 15 · Reading a field action

The same comb offers food or coating. The recipient, cost and end of the effect are now distinguishable across a save. The world log preserves older turn boundaries.''',
'''Use the bareheaded arrival at the shade cistern in CoatingWords20261215/rim-walk-arrived. Compare both sides of the note against nearby exposed sand at Height. Check actual glare and the visible ground description. The separate eastern bedroll attempt ended in a hound encounter. Leave installed awnings alone.''',
'''Tell who got coated''',
'''A paid smear now names the recipient and risk once. Refunded doses remain silent. All 30 liquid definitions keep their status labels and use the noun in sentences. The same harvest and its removal were read through F2 and Continue.''')
