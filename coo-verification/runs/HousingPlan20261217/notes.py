from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
files={
 h:'Ask a provisioner to trade. F1 on the trail hut plan shows your pack list before you pay. After buying, choose Inventory → Documents → trail hut plan → Read plan. The drawings put the door north or east. In the clearing either orientation could use the same pieces. Building by hand stays available without a plan.',
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':'A provisioner in Sill sold one reusable drawing for five drams after an ordinary sheaf sale. Continue, make a box and a panel with five timber, then Continue again. Missing pack weight fell from 37 to 24 lb. Next test an editable order for real pieces. Offer a replacement without requiring another plan. Preserve nonstacking physical identities.',
 d/'MACHINE-SYSTEMS-DESIGN.md':'A plan describes relative pieces and has no rights over a site. The first plan derives counts from its layout, reads existing fixture definitions and weights, and shows only loose pack pieces. Its sale uses the standard finite provisioner shelf. The drawing and installed state remain independent. No new machine requirement, save format, worker permission or security rule.',
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'One reusable drawing sold and read on an existing world. The pack list responded to two real recipes, and the same drawing survived Continue. Supplying loose parts remains a separate choice. Pending work includes real kit sales, progress at a particular site, a second layout and visiting workers.',
 d/'PLAYER-ACTION-AUDIT-PLAN.md':'I should be able to check what a hut would take before paying. Previously a player could place parts but had no measured drawing to buy. A provisioner now offers a plan. F1 showed the price and missing load. Reading it after making two pieces updated the count. A torn awning gave shade only. The pack count excludes installed pieces and does not estimate unfinished site work.'}
for f,txt in files.items():
 s=f.read_text();needle='## December 17 · Room beside storage'
 assert s.count(needle)==1
 link=('../' if f==h else '')+'Verification/MachineSystems/HousingPlan20261217/README.md'
 s=s.replace(needle,'## December 17 · The trail hut plan\n\n'+txt+' [Sill purchase and drawings]('+link+').\n\n'+needle)
 if f==h:s=s.replace('Trial hut assembled by hand in two orientations. Kit commerce and saved plans remain open.', 'One layout built by hand in two orientations. Its reusable drawing is for sale. Physical orders, drafting and saved custom layouts are open.')
 f.write_text(s)
with (Path(__file__).parent/'all').open('w') as out:
 out.write((Path(__file__).parent/'owned').read_text())
 for f in list(files)+sorted((d/'Verification/MachineSystems/HousingPlan20261217').iterdir()):print(f,file=out)
