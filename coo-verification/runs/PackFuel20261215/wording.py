from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Installations/HeldFixtureActions.cs')
s=p.read_text().replace('hint = " (catches " + element.Label + ")";','hint = " (near a source of " + element.Label + ")";')
p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/World/SettlingTrayTests.cs')
s=p.read_text().replace('TheSetDownRowsSayWhatTheTrayWouldCatchInEachCell_AndOtherKitsRowsAreUnchanged_Counter','TheSetDownRowsNameANearbySource_AndOtherKitsRowsAreUnchanged_Counter').replace('set down east (catches cold)','set down east (near a source of cold)').replace('two cells from the vent: the cell says what it would settle','two cells from the visible vent')
p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/World/CampKitVerbsTests.cs')
s=p.read_text().replace('r.Display.Contains("(catches ")','r.Display.Contains("(near a source of ")').replace('r.Display.Contains("catches ")','r.Display.Contains("near a source of ")')
idx=s.index('        [Test] public void CampPreviewKeepsTheTrayPacked')
s=s[:idx]+'''        [Test] public void CampPreviewNamesOnlyTheVisibleSourceWithoutPromisingTheCatch()
        {
            SeeCampGround();
            var a = Carry("CampSettlingTray"); Carry("CampSettlingTray");
            var hidden = Place("AcidPool", AX + 3, AY - 1);
            hidden.GetPart<RenderPart>().Visible = false;
            Place("FrostVent", AX + 3, AY);
            string East() => SetDownRows(a).Single(r => r.Display.StartsWith("set down east ")).Display;
            Assert.AreEqual("set down east (near a source of cold)", East());
            Zone.RemoveEntity(hidden);
            Assert.AreEqual("set down east (near a source of cold)", East());
        }

'''+s[idx:]
p.write_text(s)
