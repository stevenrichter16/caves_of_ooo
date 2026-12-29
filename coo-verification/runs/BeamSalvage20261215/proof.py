from snack import *
def label(path): return ' '.join((r/(path+'.labels.txt')).read_text().split())
def stock(src,bp):
 a=read(r/src);p=a['pid'];f=a['field_ref']
 return sorted((i,f(b,'StackCount'))for i,k,b in a['entries'].values() if k==bp and f(b,'InInventory')==p)
if __name__=='__main__':
 assert 'dry brush' not in label('hint-check/before-light')
 assert 'Gather kindling from clean, dry brush' in label('cold-clue/before-light')
 assert '5 fuel' in label('edge-fire/examine-brush') and 'gather kindling' in label('edge-fire/on-the-sand')
 assert '1 item, +5 fuel' in label('edge-pack/from-inventory')
 assert 'dry brush' not in label('edge-return/sand')
 assert sample('edge-fire-picked')==sample('edge-pack-cancel')
 assert sample('edge-fire-fed')==sample('edge-pack-fed')==sample('edge-return-back')
 assert sample('edge-return-back')[4:]==([('118013','FieldCampfire',(6,7),5.0,25.0,False)],[])
 assert stock('field-stop-ready','SalvagedTimber')==stock('small-lit','SalvagedTimber')==[('15311',1)]
 assert stock('field-stop-ready','BrushKindling')==stock('long-lit','BrushKindling')==[('15345',1)]
 assert 'Rot Choir now considers you: Disliked' in (r/'standing/played.txt').read_text()
 assert not stock('standing-changed','BrushKindling') and not stock('standing-changed','FireMoss')
 assert 'about 9 turns' in label('small/flame') and 'about 19 turns' in label('long/flame')
 for src,t,units in [('small-lit',3520,4.5),('small-continue-continue',3520,4.5),('small-continue-last',3600,0.5),('small-continue-out',3610,0),('long-lit',3520,9.5)]:
  saved=sample(src);assert saved[0]==t and saved[4][0][3]==units and not stock(src,'FireMoss')
 assert mealstock('meal-lit')==[('15341','RawMeat',1)]
 assert mealstock('cooking-after')==mealstock('after-meal-returned')==mealstock('reader-check-back')==[('15345','CookedMeat',1)]
 assert sample('cooking-after')==sample('after-meal-returned')==sample('reader-check-back')
 print('CHECKED')
