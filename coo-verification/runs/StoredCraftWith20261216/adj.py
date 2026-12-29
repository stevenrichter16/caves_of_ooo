exec(open(__file__.replace('adj.py','edit.py')).read().split("s=g/'Stations")[0])
s=g/'Stations/StationQuery.cs'
t=s.read_text(); i=t.index("        // Crafting requires");j=t.index("        /// <summary>The first",i)
s.write_text((t[:i]+t[j:]).replace(' && BesideOnly(kind)','').replace('distance <= provider.Reach && (!BesideOnly(kind) || distance == 1)','distance > 0 && distance <= provider.Reach').replace('in the actor\'s 3x3','in the eight neighboring cells'))
q=g/'Stations/StationContracts.cs';t=q.read_text();i=t.index('    /// <summary>');j=t.index('    public enum ReadinessMode')
q.write_text(t[:i]+"    /// <summary>Physical workshops require strict readiness. PresenceOnly is retained for legacy providers.</summary>\n"+t[j:].replace("1 for every shipped station (the 3x3 box).", "1 for shipped stations. A station must occupy another tile."))
a=g/'Weaponcraft/ForgePart.cs';t=a.read_text();i=t.index('        /// True when <paramref name="actor"/> stands on');j=t.index('        /// </summary>',i);a.write_text(t[:i]+'        /// True when a working forge is on one of the eight neighboring tiles.\n'+t[j:])
sub(g/'Inventory/Commands/Actions/BrewReagentsCommand.cs','''    ///  1. Still gating (§6.2): the brew is resolved (purely) at Validate
    ///     time; any outcome except a pure-Food brew requires standing on or
    ///     adjacent to an alchemy still. Food brews may be made anywhere.''','''    ///  1. A batch of non-food brews requires a working still on a
    ///     neighboring tile. Single brews and food can be made by hand.''')
for name,typ in [('Weaponcraft/ForgePartTests','Forge'),('Alchemy/BrewReagentsCommandTests','Still')]:
 p=Path('Assets/Tests/EditMode/Gameplay')/(name+'.cs');t=p.read_text()
 i=t.index('public void IsNear'+typ+'_SameCell_True()');j=t.index('        }',i)
 p.write_text(t[:i]+t[i:j].replace('SameCell_True','SameCell_False').replace('Assert.IsTrue','Assert.IsFalse')+t[j:])
