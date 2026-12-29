from pathlib import Path
d=Path(__file__).parent
yard,wood,build,content=map(Path,(d/'owned').read_text().splitlines())
def change(p,pairs):
 s=p.read_text()
 for old,new in pairs:
  assert s.count(old)==1,old
  s=s.replace(old,new)
 p.write_text(s)
change(yard,[
('''                    Assert.False(TrapJammingPart.IsJammed(trap));''','''                    Assert.False(TrapJammingPart.IsJammed(trap));
                    StringAssert.Contains("If a fallen beam blocks the service opening", trap.GetPart<ExaminablePart>().BuildExamineLine());'''),
('''                    Assert.False(DragSystem.IsBeingDragged(beam));''','''                    Assert.False(DragSystem.IsBeingDragged(beam));
                    string parked = beam.GetPart<ExaminablePart>().BuildExamineLine();
                    StringAssert.DoesNotContain("blocks the", parked);
                    StringAssert.Contains("service opening", parked);'''),
('''                string beam = f.Role("haul-bypass").GetPart<ExaminablePart>().Text.ToLowerInvariant();
                StringAssert.Contains("beam blocks the service opening", trapText);''','''                var source = f.Role("haul-bypass");
                var opening = f.Zone.GetEntityCell(source);
                opening.Explored = opening.IsVisible = true;
                Assert.True(opening.BlocksMovement());
                var details = ExamineDocumentBuilder.BuildWorld(source, f.Zone, opening);
                Assert.True(ExamineDocumentBuilder.IsCurrentSubject(details));
                string beam = details.ToPlainText().ToLowerInvariant();
                StringAssert.Contains("if a fallen beam blocks the service opening", trapText);'''),
('''                StringAssert.Contains("hatchet", beam); StringAssert.Contains("2 timber", beam);''','''                StringAssert.Contains("hatchet yields 2 salvaged timber", beam);
                Assert.AreEqual(1, beam.Split(new[] { "hatchet" }, StringSplitOptions.None).Length - 1);
                StringAssert.Contains("step aside", beam);''')])
change(content,[
('''            string armed = trap.GetPart<ExaminablePart>().BuildExamineLine();''','''            var beam = zone.GetReadOnlyEntities().Single(e => e.GetProperty(SpreadExplorationWorksites.RoleKey) == "haul-bypass");
            Assert.True(zone.GetEntityCell(beam).BlocksMovement());
            string armed = trap.GetPart<ExaminablePart>().BuildExamineLine();'''),
('''StringAssert.Contains("A fallen beam blocks the service opening", armed);''','''StringAssert.Contains("If a fallen beam blocks the service opening", armed);'''),
('''StringAssert.Contains("A fallen beam blocks the service opening", jammed);''','''StringAssert.Contains("If a fallen beam blocks the service opening", jammed);''')])
