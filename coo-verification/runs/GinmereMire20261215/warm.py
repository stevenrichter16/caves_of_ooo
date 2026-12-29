from pathlib import Path
import sys
path=Path(__file__).parent
for name in (path/'owned').read_text().splitlines()[:4]:
 p=Path(name)
 data=p.read_text()
 targets={'Ginmere':['Adversarial_RemovedNativeWaterDriesWhileSurvivingWaterRenewsItsLease'],'Sodden':['Adversarial_RemovedPoolDriesWhileSurvivingPoolKeepsItsNativeLease'],'Beating':['Adversarial_RemovedPoolDriesWhileSurvivingPoolKeepsItsNativeLease','Adversarial_ApproachesSkirtThreeIntactNativeBrineBasins'],'Stump':['RefinedWaterUsesPoolOwnershipWhileDrinkingCupsStayDry']}
 for method in targets[p.name.split('Composition')[0]]:
  start=data.index('public void '+method+'(');i=data.index('{',start)+1
  assert 'using var liquids' not in data[i:i+90]
  data=data[:i]+'\n            using var liquids = new ShippedLiquidScope();'+data[i:]
 p.write_text(data)
