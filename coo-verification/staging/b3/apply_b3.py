import json
C='/Users/steven/coo-verification/clone'
def patch_text(s, old, new, label, count=1):
    assert s.count(old)==count, (label, s.count(old)); return s.replace(old,new)
AFTER = {
 'StillleafSearcher_1': [
  "Hollin does not look up. 'A bearer. The survey maps agree with each other this morning, which they have not done in my lifetime. I have entered it. I have also entered, in the margin, that nobody asked the bearer what a thousand mornings cost. Someone should read that, later.'",
  "'Everyone is naming everything. The Recension has never been busier or less needed.' She turns a page. 'They say the Reader is tired. The Reader has never been tired. I have entered it as rumour, which is all the Mainline will let me call it.'",
  "'The green is in the stacks. It is very gentle with the paper; it reads before it takes. I keep writing, because it is what I do, and because whatever this becomes will keep this too.'",
  "'Sealed. The Mainline has filed the world under continuing, and so have I. It does not feel like continuing. It feels like being kept.'"],
 'StillleafIndexer_1': [
  "'Entered: the seventh interval, occupied. Status: continuing.' The gloved hand stops over the line. 'The file does not editorialise. It would like to, this once.'",
  "'Entered: the Six, ageing. Curation has opened a file for each of them, which is presumptuous, and correct.' A pause. 'They are not frightened. The file does not know where to put that.'",
  "'Entered: the substrate, at the Root. The files are intact; the Choir prefers them intact. I am told this is kindness. The file has no heading for it.'",
  "'Entered: the Root, sealed. Status: continuing, forever.' Teodra Halm looks up. 'Curation's whole discipline, applied to the world. I thought I would be glad. The file says I am.'"],
 'ChoirTendril_1': [
  "'A bearer. We felt the new binding close over the soil like skin over a cut. We are still here, walker, and still hungry, and still patient. So is a bearer, for a while.'",
  "'Everyone names everyone now. It tickles, down in the substrate. We are learning to be named back. We do not know yet whether we like it; we are finding out slowly, which is how we find out everything.'",
  "'You carried us down. We are grateful, and soon there will be no one to be grateful to: only us, and us is everyone. Do not be afraid of the green. It remembers you already.'",
  "'Sealed. We cannot reach it now. We will wait. The soil is patient, and so are we, longer than a seal, longer than the ones who tend it.'"],
 'PalimpsestEcho_1': [
  "'The page of the Three Dispositions has a new line under the third, in no hand the archive knows. It says: held. Nothing after it. I have left the space after it blank, which is the most honest thing I have ever entered.'",
  "'Every margin in the archive is filling with names, and none of them are ours. I have never been so glad to be crowded out. The third hand's entries were quiet about this. They still are.'",
  "'The first disposition is complete: gathered. I remember everything, and I have begun to remember it in a voice that is not quite mine. It is a kind voice. I am recording that it is kind, so that someone will know I noticed.'",
  "'The second disposition: kept. I will remember this exactly as it is, forever. That was always the promise.' The echo pauses mid-line. 'And the threat. Enter both.'"],
}
def choices_block(indent):
    out=''
    for n in range(1,5):
        out+=(f'{indent}{{\n{indent}  "Text": "What has changed?",\n{indent}  "Target": "After{n}",\n'
              f'{indent}  "Predicates": [ {{ "Key": "IfFact", "Value": "Ending:=:{n}" }} ]\n{indent}}},\n')
    return out
def nodes_block(texts, indent):
    out=''
    for n,t in enumerate(texts,1):
        assert '"' not in t
        out+=(f',\n{indent}{{\n{indent}  "ID": "After{n}",\n{indent}  "Text": "{t}",\n{indent}  "AllowEscape": true,\n'
              f'{indent}  "Choices": [ {{ "Text": "Back.", "Target": "Start" }}, {{ "Text": "Farewell.", "Target": "End" }} ]\n{indent}}}')
    return out
def insert_choices_before_start_farewell(s, conv_id):
    i=s.index('"ID": "%s"'%conv_id); i=s.index('"ID": "Start"', i); j=s.index('"Text": "Farewell."', i); k=s.rfind('{', 0, j); ls=s.rfind('\n', 0, k)+1
    indent=s[ls:k]; return s[:ls]+choices_block(indent)+s[ls:]
# ── StillleafArchive.json: the two offers close after an ending; Hollin and Halm speak after
p=f'{C}/Assets/Resources/Content/Conversations/StillleafArchive.json'; s=open(p).read()
for prop in ('KeepMemoryMarbleGiven','KeepMuteStoneGiven'):
    s=patch_text(s, '"Predicates": [ { "Key": "IfNotHaveProperty", "Value": "%s" } ],' % prop,
                    '"Predicates": [ { "Key": "IfNotHaveProperty", "Value": "%s" }, { "Key": "IfFact", "Value": "Ending:=:0" } ],' % prop, prop)
s=insert_choices_before_start_farewell(s,'StillleafSearcher_1'); s=insert_choices_before_start_farewell(s,'StillleafIndexer_1')
tail_searcher='''          ]
        }
      ]
    },
    {
      "ID": "StillleafIndexer_1",'''
s=patch_text(s, tail_searcher, '          ]\n        }'+nodes_block(AFTER['StillleafSearcher_1'],'        ')+'\n      ]\n    },\n    {\n      "ID": "StillleafIndexer_1",', 'searcher tail')
end='''          ]
        }
      ]
    }
  ]
}'''
assert s.rstrip().endswith(end), 'indexer tail'
s=s[:s.rstrip().rfind(end)]+'          ]\n        }'+nodes_block(AFTER['StillleafIndexer_1'],'        ')+'\n      ]\n    }\n  ]\n}\n'
open(p,'w').write(s); json.load(open(p)); print('StillleafArchive.json: offers gated; Hollin and Halm speak after')
# ── RotChoir.json: the thread closes after an ending; the tendrils speak after
p=f'{C}/Assets/Resources/Content/Conversations/RotChoir.json'; s=open(p).read()
s=patch_text(s, '"Predicates": [{ "Key": "IfNotHaveProperty", "Value": "GatherCuttingGiven" }]', '"Predicates": [{ "Key": "IfNotHaveProperty", "Value": "GatherCuttingGiven" }, { "Key": "IfFact", "Value": "Ending:=:0" }]', 'thread')
s=insert_choices_before_start_farewell(s,'ChoirTendril_1')
tail_tendril='''        "Choices": [{ "Text": "Farewell.", "Target": "End" }]
      }
    ]
    },
    {
      "ID": "Mogu_1",'''
s=patch_text(s, tail_tendril, '        "Choices": [{ "Text": "Farewell.", "Target": "End" }]\n      }'+nodes_block(AFTER['ChoirTendril_1'],'      ')+'\n    ]\n    },\n    {\n      "ID": "Mogu_1",', 'tendril tail')
open(p,'w').write(s); json.load(open(p)); print('RotChoir.json: thread gated; tendrils speak after')
# ── Palimpsest.json: the echo speaks after
p=f'{C}/Assets/Resources/Content/Conversations/Palimpsest.json'; s=open(p).read()
s=insert_choices_before_start_farewell(s,'PalimpsestEcho_1')
end='''          ]
        }
      ]
    }
  ]
}'''
assert s.rstrip().endswith(end), 'echo tail'
s=s[:s.rstrip().rfind(end)]+'          ]\n        }'+nodes_block(AFTER['PalimpsestEcho_1'],'        ')+'\n      ]\n    }\n  ]\n}\n'
open(p,'w').write(s); json.load(open(p)); print('Palimpsest.json: the echo speaks after')
# ── structural checks
for f,conv in (('StillleafArchive.json','StillleafSearcher_1'),('StillleafArchive.json','StillleafIndexer_1'),('RotChoir.json','ChoirTendril_1'),('Palimpsest.json','PalimpsestEcho_1')):
    d=json.load(open(f'{C}/Assets/Resources/Content/Conversations/{f}')); c=next(x for x in d['Conversations'] if x['ID']==conv)
    ids=[n['ID'] for n in c['Nodes']]; assert all(f'After{n}' in ids for n in range(1,5)), (conv, ids)
    st=next(n for n in c['Nodes'] if n['ID']=='Start'); assert st['Choices'][-1]['Text']=='Farewell.' and sum(1 for ch in st['Choices'] if ch['Target'].startswith('After'))==4, conv
    for n in c['Nodes']:
        t=(n.get('Text') or '').lower()
        if n['ID'].startswith('After'): assert ' best' not in t and 'naro' not in t, (conv, n['ID'])
        if conv=='ChoirTendril_1': assert 'dead' not in t and ' died' not in t, n['ID']
print('B.3 applied')
