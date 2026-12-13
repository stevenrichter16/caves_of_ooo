using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using System;
using System.Collections.Generic;

namespace CavesOfOoo.Tests
{
    public class WorldMapTests
    {
        private EntityFactory _factory;

        [Test]
        public void MissingCellsReturnUnknownUntilTheirLayerExists()
        {
            var map = new WorldMap(17)
            {
                POIs = new PointOfInterest[1, 1], Tiles = new BiomeType[2, 2], Visited = null
            };
            var poi = new PointOfInterest(POIType.Village, "Market", tier: 1);
            map.SetPOI(1, 1, poi);
            map.MarkVisited(1, 1);
            Assert.False(map.HasPOI(1, 1));
            Assert.False(map.IsVisited(1, 1));
            Assert.AreEqual(BiomeType.Cave, map.GetBiome(2, 0));
            Assert.DoesNotThrow(map.RehydrateAuthoredSinkholes);
            Assert.DoesNotThrow(map.RehydrateMultiCellPilot);
            map.SetPOI(0, 0, poi);
            Assert.AreSame(poi, map.GetPOI(0, 0));
        }

        private const string TestBlueprints = @"{
          ""Objects"": [
            { ""Name"": ""GoldCoin"", ""Inherits"": ""PhysicalObject"" },
            { ""Name"": ""WoodenBarrel"", ""Inherits"": ""PhysicalObject"" },
            { ""Name"": ""Hedge"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }]}] },
            { ""Name"": ""CropRow"", ""Inherits"": ""Grass"" },
            { ""Name"": ""RoadStone"", ""Inherits"": ""Floor"" },
            { ""Name"": ""SandstoneFloor"", ""Inherits"": ""Floor"" },
            { ""Name"": ""SaltCrust"", ""Inherits"": ""Floor"" },
            { ""Name"": ""BrinePool"", ""Inherits"": ""Floor"" },
            { ""Name"": ""Bones"", ""Inherits"": ""Floor"" },
            { ""Name"": ""DuneCrest"", ""Inherits"": ""Wall"" },
            { ""Name"": ""PaleSaltVein"", ""Inherits"": ""Wall"" },
            { ""Name"": ""FlowerField"", ""Inherits"": ""Grass"" },
            { ""Name"": ""Reeds"", ""Inherits"": ""Grass"" },
            { ""Name"": ""MirePool"", ""Inherits"": ""Grass"" },
            { ""Name"": ""Duckboard"", ""Inherits"": ""Grass"" },
            { ""Name"": ""BogTakenBody"", ""Inherits"": ""Grass"" },
            { ""Name"": ""DeadTree"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }]}] },
            { ""Name"": ""PeatBank"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }]}] },
            { ""Name"": ""MawToad"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }]}] },
            {
              ""Name"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""?"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" },
                  { ""Key"": ""RenderLayer"", ""Value"": ""0"" }
                ]},
                { ""Name"": ""Physics"", ""Params"": [] }
              ]
            },
            {
              ""Name"": ""Terrain"",
              ""Inherits"": ""PhysicalObject"",
              ""Tags"": [
                { ""Key"": ""Terrain"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""Floor"",
              ""Inherits"": ""Terrain"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""floor"" },
                  { ""Key"": ""RenderString"", ""Value"": ""."" },
                  { ""Key"": ""ColorString"", ""Value"": ""&K"" }
                ]}
              ]
            },
            {
              ""Name"": ""Rubble"",
              ""Inherits"": ""Terrain"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""rubble"" },
                  { ""Key"": ""RenderString"", ""Value"": "","" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" }
                ]}
              ]
            },
            {
              ""Name"": ""Wall"",
              ""Inherits"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""wall"" },
                  { ""Key"": ""RenderString"", ""Value"": ""#"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&K"" }
                ]},
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ]}
              ],
              ""Tags"": [
                { ""Key"": ""Solid"", ""Value"": """" },
                { ""Key"": ""Wall"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""TepuiStone"",
              ""Inherits"": ""Terrain"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""pink stone"" },
                  { ""Key"": ""RenderString"", ""Value"": ""."" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" }
                ]}
              ]
            },
            { ""Name"": ""SprayPool"", ""Inherits"": ""Terrain"", ""Parts"": [] },
            { ""Name"": ""DescentLedge"", ""Inherits"": ""Terrain"", ""Parts"": [] },
            { ""Name"": ""GrainRidge"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }] }] },
            { ""Name"": ""StoneDome"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }] }] },
            { ""Name"": ""TankBrocchinia"", ""Inherits"": ""Terrain"", ""Parts"": [] },
            { ""Name"": ""TepuiboneVein"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }] }] },
            {
              ""Name"": ""TepuiWall"",
              ""Inherits"": ""Wall"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""pink stone outcrop"" },
                  { ""Key"": ""RenderString"", ""Value"": ""#"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" }
                ]}
              ]
            },
            {
              ""Name"": ""Sand"",
              ""Inherits"": ""Terrain"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""sand"" },
                  { ""Key"": ""RenderString"", ""Value"": ""."" },
                  { ""Key"": ""ColorString"", ""Value"": ""&W"" }
                ]}
              ]
            },
            {
              ""Name"": ""SandstoneWall"",
              ""Inherits"": ""Wall"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""sandstone wall"" },
                  { ""Key"": ""RenderString"", ""Value"": ""#"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&W"" }
                ]}
              ]
            },
            {
              ""Name"": ""Rock"",
              ""Inherits"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""rock"" },
                  { ""Key"": ""RenderString"", ""Value"": ""o"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" }
                ]},
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ]}
              ],
              ""Tags"": [
                { ""Key"": ""Solid"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""Grass"",
              ""Inherits"": ""Terrain"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""grass"" },
                  { ""Key"": ""RenderString"", ""Value"": ""."" },
                  { ""Key"": ""ColorString"", ""Value"": ""&g"" }
                ]}
              ]
            },
            {
              ""Name"": ""VineWall"",
              ""Inherits"": ""Wall"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""vine wall"" },
                  { ""Key"": ""RenderString"", ""Value"": ""#"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&G"" }
                ]}
              ]
            },
            {
              ""Name"": ""Tree"",
              ""Inherits"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""tree"" },
                  { ""Key"": ""RenderString"", ""Value"": ""T"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&G"" }
                ]},
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ]}
              ],
              ""Tags"": [
                { ""Key"": ""Solid"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""StoneFloor"",
              ""Inherits"": ""Terrain"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""stone floor"" },
                  { ""Key"": ""RenderString"", ""Value"": ""."" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" }
                ]}
              ]
            },
            {
              ""Name"": ""StoneWall"",
              ""Inherits"": ""Wall"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""stone wall"" },
                  { ""Key"": ""RenderString"", ""Value"": ""#"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&w"" }
                ]}
              ]
            },
            {
              ""Name"": ""Stalagmite"",
              ""Inherits"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""stalagmite"" },
                  { ""Key"": ""RenderString"", ""Value"": ""^"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" }
                ]},
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ]}
              ],
              ""Tags"": [
                { ""Key"": ""Solid"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""Creature"",
              ""Inherits"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""?"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" },
                  { ""Key"": ""RenderLayer"", ""Value"": ""10"" }
                ]},
                { ""Name"": ""MeleeWeapon"", ""Params"": [
                  { ""Key"": ""BaseDamage"", ""Value"": ""1d2"" }
                ]},
                { ""Name"": ""Armor"", ""Params"": [] },
                { ""Name"": ""Inventory"", ""Params"": [
                  { ""Key"": ""MaxWeight"", ""Value"": ""150"" }
                ]}
              ],
              ""Stats"": [
                { ""Name"": ""Hitpoints"", ""Value"": 1, ""Min"": 0, ""Max"": 999 },
                { ""Name"": ""Strength"", ""Value"": 10, ""Min"": 1, ""Max"": 50 },
                { ""Name"": ""Agility"", ""Value"": 10, ""Min"": 1, ""Max"": 50 },
                { ""Name"": ""Toughness"", ""Value"": 10, ""Min"": 1, ""Max"": 50 },
                { ""Name"": ""Intelligence"", ""Value"": 10, ""Min"": 1, ""Max"": 50 },
                { ""Name"": ""Willpower"", ""Value"": 10, ""Min"": 1, ""Max"": 50 },
                { ""Name"": ""Ego"", ""Value"": 10, ""Min"": 1, ""Max"": 50 },
                { ""Name"": ""Speed"", ""Value"": 100, ""Min"": 0, ""Max"": 999 }
              ],
              ""Tags"": [
                { ""Key"": ""Creature"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""MarlbackScrabbler"",
              ""Inherits"": ""Creature"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""marlback"" },
                  { ""Key"": ""RenderString"", ""Value"": ""s"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&w"" }
                ]},
                { ""Name"": ""MeleeWeapon"", ""Params"": [
                  { ""Key"": ""BaseDamage"", ""Value"": ""1d4"" }
                ]},
                { ""Name"": ""Armor"", ""Params"": [
                  { ""Key"": ""AV"", ""Value"": ""2"" },
                  { ""Key"": ""DV"", ""Value"": ""1"" }
                ]}
              ],
              ""Stats"": [
                { ""Name"": ""Hitpoints"", ""Value"": 15, ""Min"": 0, ""Max"": 15 },
                { ""Name"": ""Strength"", ""Value"": 16 },
                { ""Name"": ""Agility"", ""Value"": 14 },
                { ""Name"": ""Toughness"", ""Value"": 14 }
              ],
              ""Tags"": [
                { ""Key"": ""Faction"", ""Value"": ""OutlandRaiders"" },
                { ""Key"": ""Tier"", ""Value"": ""1"" }
              ]
            },
            {
              ""Name"": ""Player"",
              ""Inherits"": ""Creature"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""player"" },
                  { ""Key"": ""RenderString"", ""Value"": ""@"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&Y"" }
                ]}
              ],
              ""Stats"": [
                { ""Name"": ""Hitpoints"", ""Value"": 20, ""Min"": 0, ""Max"": 20 },
                { ""Name"": ""Strength"", ""Value"": 18 },
                { ""Name"": ""Agility"", ""Value"": 18 },
                { ""Name"": ""Toughness"", ""Value"": 18 }
              ],
              ""Tags"": [
                { ""Key"": ""Player"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""Dagger"",
              ""Inherits"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""dagger"" },
                  { ""Key"": ""RenderString"", ""Value"": ""/"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&c"" }
                ]},
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Takeable"", ""Value"": ""true"" }
                ]}
              ],
              ""Tags"": [
                { ""Key"": ""Item"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""LongSword"",
              ""Inherits"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""long sword"" },
                  { ""Key"": ""RenderString"", ""Value"": ""/"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&y"" }
                ]},
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Takeable"", ""Value"": ""true"" }
                ]}
              ],
              ""Tags"": [
                { ""Key"": ""Item"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""LeatherArmor"",
              ""Inherits"": ""PhysicalObject"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""leather armor"" },
                  { ""Key"": ""RenderString"", ""Value"": ""["" },
                  { ""Key"": ""ColorString"", ""Value"": ""&w"" }
                ]},
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Takeable"", ""Value"": ""true"" }
                ]}
              ],
              ""Tags"": [
                { ""Key"": ""Item"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""MarlbackGleaner"",
              ""Inherits"": ""MarlbackScrabbler"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""marlback gleaner"" }
                ]}
              ]
            },
            {
              ""Name"": ""MarlbackTunnelguard"",
              ""Inherits"": ""MarlbackScrabbler"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""marlback tunnelguard"" }
                ]}
              ]
            },
            {
              ""Name"": ""StairsDown"",
              ""Inherits"": ""Terrain"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""stairs leading down"" },
                  { ""Key"": ""RenderString"", ""Value"": "">"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&W"" }
                ]},
                { ""Name"": ""StairsDown"", ""Params"": [] }
              ],
              ""Tags"": [{ ""Key"": ""StairsDown"", ""Value"": """" }]
            },
            {
              ""Name"": ""StairsUp"",
              ""Inherits"": ""Terrain"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""stairs leading up"" },
                  { ""Key"": ""RenderString"", ""Value"": ""<"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&W"" }
                ]},
                { ""Name"": ""StairsUp"", ""Params"": [] }
              ],
              ""Tags"": [{ ""Key"": ""StairsUp"", ""Value"": """" }]
            },
            {
              ""Name"": ""Villager"",
              ""Inherits"": ""Creature"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""villager"" },
                  { ""Key"": ""RenderString"", ""Value"": ""v"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&w"" }
                ]}
              ]
            },
            {
              ""Name"": ""Tinker"",
              ""Inherits"": ""Creature"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""tinker"" },
                  { ""Key"": ""RenderString"", ""Value"": ""t"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&c"" }
                ]}
              ]
            },
            {
              ""Name"": ""Merchant"",
              ""Inherits"": ""Creature"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""DisplayName"", ""Value"": ""merchant"" },
                  { ""Key"": ""RenderString"", ""Value"": ""m"" },
                  { ""Key"": ""ColorString"", ""Value"": ""&Y"" }
                ]}
              ]
            },
            { ""Name"": ""Elder"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""elder"" }, { ""Key"": ""RenderString"", ""Value"": ""E"" }, { ""Key"": ""ColorString"", ""Value"": ""&W"" }]}], ""Tags"": [{ ""Key"": ""Faction"", ""Value"": ""Villagers"" }] },
            { ""Name"": ""Warden"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""warden"" }, { ""Key"": ""RenderString"", ""Value"": ""@"" }, { ""Key"": ""ColorString"", ""Value"": ""&r"" }]}], ""Tags"": [{ ""Key"": ""Faction"", ""Value"": ""Villagers"" }] },
            { ""Name"": ""CaveBat"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""cave bat"" }, { ""Key"": ""RenderString"", ""Value"": ""b"" }, { ""Key"": ""ColorString"", ""Value"": ""&K"" }]}] },
            { ""Name"": ""CaveSlime"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""cave slime"" }, { ""Key"": ""RenderString"", ""Value"": ""j"" }, { ""Key"": ""ColorString"", ""Value"": ""&g"" }]}] },
            { ""Name"": ""CaveBear"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""cave bear"" }, { ""Key"": ""RenderString"", ""Value"": ""B"" }, { ""Key"": ""ColorString"", ""Value"": ""&y"" }]}] },
            { ""Name"": ""Scorpion"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""scorpion"" }, { ""Key"": ""RenderString"", ""Value"": ""x"" }, { ""Key"": ""ColorString"", ""Value"": ""&W"" }]}] },
            { ""Name"": ""DesertBandit"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""desert bandit"" }, { ""Key"": ""RenderString"", ""Value"": ""h"" }, { ""Key"": ""ColorString"", ""Value"": ""&y"" }]}] },
            { ""Name"": ""SandWurm"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""sand wurm"" }, { ""Key"": ""RenderString"", ""Value"": ""W"" }, { ""Key"": ""ColorString"", ""Value"": ""&W"" }]}] },
            { ""Name"": ""GiantSpider"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""giant spider"" }, { ""Key"": ""RenderString"", ""Value"": ""S"" }, { ""Key"": ""ColorString"", ""Value"": ""&G"" }]}] },
            { ""Name"": ""Viper"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""viper"" }, { ""Key"": ""RenderString"", ""Value"": ""~"" }, { ""Key"": ""ColorString"", ""Value"": ""&g"" }]}] },
            { ""Name"": ""JungleApe"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""jungle ape"" }, { ""Key"": ""RenderString"", ""Value"": ""A"" }, { ""Key"": ""ColorString"", ""Value"": ""&G"" }]}] },
            { ""Name"": ""RuinScavenger"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""ruin scavenger"" }, { ""Key"": ""RenderString"", ""Value"": ""r"" }, { ""Key"": ""ColorString"", ""Value"": ""&K"" }]}] },
            { ""Name"": ""SkeletalSentry"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""skeletal sentry"" }, { ""Key"": ""RenderString"", ""Value"": ""Z"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}] },
            { ""Name"": ""StoneGolem"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""stone golem"" }, { ""Key"": ""RenderString"", ""Value"": ""G"" }, { ""Key"": ""ColorString"", ""Value"": ""&y"" }]}] },
            { ""Name"": ""Glowmaw"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""glowmaw"" }, { ""Key"": ""RenderString"", ""Value"": ""g"" }, { ""Key"": ""ColorString"", ""Value"": ""&r"" }]}] },
            { ""Name"": ""GlassScorpion"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""glass scorpion"" }, { ""Key"": ""RenderString"", ""Value"": ""s"" }, { ""Key"": ""ColorString"", ""Value"": ""&W"" }]}] },
            { ""Name"": ""SporeShambler"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""spore shambler"" }, { ""Key"": ""RenderString"", ""Value"": ""f"" }, { ""Key"": ""ColorString"", ""Value"": ""&g"" }]}] },
            { ""Name"": ""CharredHusk"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""charred husk"" }, { ""Key"": ""RenderString"", ""Value"": ""H"" }, { ""Key"": ""ColorString"", ""Value"": ""&r"" }]}] },
            { ""Name"": ""BrassHusk"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""brass husk"" }, { ""Key"": ""RenderString"", ""Value"": ""H"" }, { ""Key"": ""ColorString"", ""Value"": ""&y"" }]}] },
            { ""Name"": ""PalimpsestEcho"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""palimpsest echo"" }, { ""Key"": ""RenderString"", ""Value"": ""p"" }, { ""Key"": ""ColorString"", ""Value"": ""&m"" }]}] },
            { ""Name"": ""ChoirTendril"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""choir tendril"" }, { ""Key"": ""RenderString"", ""Value"": ""T"" }, { ""Key"": ""ColorString"", ""Value"": ""&m"" }]}] },
            { ""Name"": ""MarlbackBreacher"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""marlback breacher"" }, { ""Key"": ""RenderString"", ""Value"": ""S"" }]}] },
            { ""Name"": ""Mosshulk"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""mosshulk"" }, { ""Key"": ""RenderString"", ""Value"": ""M"" }]}] },
            { ""Name"": ""DuneLurker"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""dune lurker"" }, { ""Key"": ""RenderString"", ""Value"": ""d"" }]}] },
            { ""Name"": ""BrittleHound"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""brittle hound"" }, { ""Key"": ""RenderString"", ""Value"": ""b"" }]}] },
            { ""Name"": ""Rotling"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""rotling"" }, { ""Key"": ""RenderString"", ""Value"": ""r"" }]}] },
            { ""Name"": ""CanopyStrangler"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""canopy strangler"" }, { ""Key"": ""RenderString"", ""Value"": ""C"" }]}] },
            { ""Name"": ""VaultSentinel"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""vault sentinel"" }, { ""Key"": ""RenderString"", ""Value"": ""V"" }]}] },
            { ""Name"": ""MarlbackWallkeeper"", ""Inherits"": ""MarlbackScrabbler"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""marlback wallkeeper"" }]}] },
            { ""Name"": ""DesertProwler"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""desert prowler"" }, { ""Key"": ""RenderString"", ""Value"": ""D"" }, { ""Key"": ""ColorString"", ""Value"": ""&W"" }]}] },
            { ""Name"": ""JungleStalker"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""jungle stalker"" }, { ""Key"": ""RenderString"", ""Value"": ""J"" }, { ""Key"": ""ColorString"", ""Value"": ""&G"" }]}] },
            { ""Name"": ""AncientGuardian"", ""Inherits"": ""Creature"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""ancient guardian"" }, { ""Key"": ""RenderString"", ""Value"": ""H"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}] },
            { ""Name"": ""Cactus"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""cactus"" }, { ""Key"": ""RenderString"", ""Value"": ""t"" }, { ""Key"": ""ColorString"", ""Value"": ""&g"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Solid"", ""Value"": """" }] },
            { ""Name"": ""Bush"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""bush"" }, { ""Key"": ""RenderString"", ""Value"": "";"" }, { ""Key"": ""ColorString"", ""Value"": ""&G"" }]}] },
            { ""Name"": ""Pillar"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""pillar"" }, { ""Key"": ""RenderString"", ""Value"": ""I"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Solid"", ""Value"": """" }] },
            { ""Name"": ""BrokenColumn"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""broken column"" }, { ""Key"": ""RenderString"", ""Value"": "","" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}] },
            { ""Name"": ""BerryBush"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""berry bush"" }, { ""Key"": ""RenderString"", ""Value"": "";"" }]}] },
            { ""Name"": ""Beehive"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""beehive"" }, { ""Key"": ""RenderString"", ""Value"": ""6"" }]}] },
            { ""Name"": ""HollowStump"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""hollow stump"" }, { ""Key"": ""RenderString"", ""Value"": ""u"" }]}] },
            { ""Name"": ""MushroomRing"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""mushroom ring"" }, { ""Key"": ""RenderString"", ""Value"": "":"" }]}] },
            { ""Name"": ""Signpost"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""signpost"" }, { ""Key"": ""RenderString"", ""Value"": ""I"" }]}] },
            { ""Name"": ""ConvalescencePool"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""convalessence spring"" }, { ""Key"": ""RenderString"", ""Value"": ""~"" }]}] },
            { ""Name"": ""MemoryBathPool"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""memory-bath pool"" }, { ""Key"": ""RenderString"", ""Value"": ""~"" }]}] },
            { ""Name"": ""Crate"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""crate"" }, { ""Key"": ""RenderString"", ""Value"": ""0"" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""Battleaxe"", ""Inherits"": ""Item"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""battleaxe"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }]}] },
            { ""Name"": ""Claymore"", ""Inherits"": ""Item"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""claymore"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }]}] },
            { ""Name"": ""Greatsword"", ""Inherits"": ""Item"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""greatsword"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }]}] },
            { ""Name"": ""IronBuckler"", ""Inherits"": ""Item"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""ironbuckler"" }, { ""Key"": ""RenderString"", ""Value"": ""["" }]}] },
            { ""Name"": ""IronshodBoots"", ""Inherits"": ""Item"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""ironshodboots"" }, { ""Key"": ""RenderString"", ""Value"": ""["" }]}] },
            { ""Name"": ""LeatherCap"", ""Inherits"": ""Item"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""leathercap"" }, { ""Key"": ""RenderString"", ""Value"": ""["" }]}] },
            { ""Name"": ""WardedCloak"", ""Inherits"": ""Item"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""wardedcloak"" }, { ""Key"": ""RenderString"", ""Value"": ""["" }]}] },
            { ""Name"": ""Warhammer"", ""Inherits"": ""Item"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""warhammer"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }]}] },
            { ""Name"": ""Sack"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""sack"" }, { ""Key"": ""RenderString"", ""Value"": ""u"" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""Urn"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""urn"" }, { ""Key"": ""RenderString"", ""Value"": ""8"" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""StrongBox"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""strongbox"" }, { ""Key"": ""RenderString"", ""Value"": ""="" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""OreCache"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""ore cache"" }, { ""Key"": ""RenderString"", ""Value"": ""*"" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""BoneCache"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""bone cache"" }, { ""Key"": ""RenderString"", ""Value"": "","" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""WovenBasket"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""basket"" }, { ""Key"": ""RenderString"", ""Value"": ""u"" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""HollowLog"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""hollow log"" }, { ""Key"": ""RenderString"", ""Value"": ""="" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""Reliquary"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""reliquary"" }, { ""Key"": ""RenderString"", ""Value"": ""="" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""Bookshelf"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""bookshelf"" }, { ""Key"": ""RenderString"", ""Value"": ""n"" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""WeaponRack"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""weapon rack"" }, { ""Key"": ""RenderString"", ""Value"": ""T"" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""AlchemyShelf"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""alchemy shelf"" }, { ""Key"": ""RenderString"", ""Value"": ""n"" }]}, { ""Name"": ""Container"", ""Params"": [{ ""Key"": ""MaxItems"", ""Value"": ""8"" }]}] },
            { ""Name"": ""MirrorMucilagePool"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""mirror-mucilage seep"" }, { ""Key"": ""RenderString"", ""Value"": ""~"" }]}] },
            { ""Name"": ""Campfire"", ""Inherits"": ""Terrain"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""campfire"" }, { ""Key"": ""RenderString"", ""Value"": ""*"" }, { ""Key"": ""ColorString"", ""Value"": ""&R"" }]}] },
            { ""Name"": ""Well"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""well"" }, { ""Key"": ""RenderString"", ""Value"": ""O"" }, { ""Key"": ""ColorString"", ""Value"": ""&c"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Solid"", ""Value"": """" }] },
            { ""Name"": ""MarketStall"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""market stall"" }, { ""Key"": ""RenderString"", ""Value"": ""="" }, { ""Key"": ""ColorString"", ""Value"": ""&y"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Solid"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Solid"", ""Value"": """" }] },
            { ""Name"": ""ChainMail"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""chain mail"" }, { ""Key"": ""RenderString"", ""Value"": ""["" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""IronHelmet"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""iron helmet"" }, { ""Key"": ""RenderString"", ""Value"": ""^"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""HealingTonic"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""healing tonic"" }, { ""Key"": ""RenderString"", ""Value"": ""!"" }, { ""Key"": ""ColorString"", ""Value"": ""&r"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""SpeedTonic"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""speed tonic"" }, { ""Key"": ""RenderString"", ""Value"": ""!"" }, { ""Key"": ""ColorString"", ""Value"": ""&c"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""StrengthTonic"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""strength tonic"" }, { ""Key"": ""RenderString"", ""Value"": ""!"" }, { ""Key"": ""ColorString"", ""Value"": ""&R"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""ShortSword"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""short sword"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""Mace"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""mace"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""Spear"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""spear"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""Hatchet"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""hatchet"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""Cudgel"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""cudgel"" }, { ""Key"": ""RenderString"", ""Value"": ""/"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""Buckler"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""buckler"" }, { ""Key"": ""RenderString"", ""Value"": "")"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""LeatherBoots"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""leather boots"" }, { ""Key"": ""RenderString"", ""Value"": ""["" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""LeatherGloves"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""leather gloves"" }, { ""Key"": ""RenderString"", ""Value"": ""["" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""Cloak"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""cloak"" }, { ""Key"": ""RenderString"", ""Value"": ""("" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""Starapple"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""starapple"" }, { ""Key"": ""RenderString"", ""Value"": ""%"" }, { ""Key"": ""ColorString"", ""Value"": ""&M"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""Mushroom"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""mushroom"" }, { ""Key"": ""RenderString"", ""Value"": ""%"" }, { ""Key"": ""ColorString"", ""Value"": ""&w"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] },
            { ""Name"": ""DriedMeat"", ""Inherits"": ""PhysicalObject"", ""Parts"": [{ ""Name"": ""Render"", ""Params"": [{ ""Key"": ""DisplayName"", ""Value"": ""dried meat"" }, { ""Key"": ""RenderString"", ""Value"": ""%"" }, { ""Key"": ""ColorString"", ""Value"": ""&y"" }]}, { ""Name"": ""Physics"", ""Params"": [{ ""Key"": ""Takeable"", ""Value"": ""true"" }]}], ""Tags"": [{ ""Key"": ""Item"", ""Value"": """" }] }
          ]
        }";

        [SetUp]
        public void SetUp()
        {
            _factory = new EntityFactory();
            _factory.LoadBlueprints(TestBlueprints);
        }

        // ================================================================
        // Helper methods
        // ================================================================

        /// <summary>
        /// Create an OverworldZoneManager with the test factory and a given seed.
        /// </summary>
        private OverworldZoneManager CreateManager(int seed = 42)
        {
            return new OverworldZoneManager(_factory, seed);
        }

        /// <summary>
        /// Run a biome builder pipeline (Border + builder) with a known seed and return the zone.
        /// </summary>
        private Zone RunBiomePipeline(IZoneBuilder biomeBuilder, int seed = 42)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(biomeBuilder);
            var zone = new Zone("TestZone");
            var rng = new System.Random(seed);
            pipeline.Generate(zone, _factory, rng);
            return zone;
        }

        /// <summary>
        /// Run a full biome pipeline (builder + Connectivity) with a known seed.
        /// No border walls — like Qud, edges are seamless.
        /// </summary>
        private Zone RunFullPipeline(IZoneBuilder biomeBuilder, int seed = 42)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(biomeBuilder);
            pipeline.AddBuilder(new ConnectivityBuilder());
            var zone = new Zone("TestZone");
            var rng = new System.Random(seed);
            pipeline.Generate(zone, _factory, rng);
            return zone;
        }

        /// <summary>
        /// Count passable interior cells (not on the border) in a zone.
        /// </summary>
        private int CountPassableInterior(Zone zone)
        {
            int count = 0;
            for (int x = 1; x < Zone.Width - 1; x++)
            {
                for (int y = 1; y < Zone.Height - 1; y++)
                {
                    if (zone.GetCell(x, y).IsPassable())
                        count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Check if the zone contains at least one entity created from a given blueprint.
        /// </summary>
        private bool ZoneHasBlueprint(Zone zone, string blueprintName)
        {
            var entities = zone.GetAllEntities();
            foreach (var e in entities)
            {
                if (e.BlueprintName == blueprintName)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Count how many cells are reachable from a start point via flood fill.
        /// </summary>
        private int FloodFillCount(Zone zone, int startX, int startY)
        {
            var visited = ConnectivityBuilder.FloodFill(zone, startX, startY);
            int count = 0;
            for (int x = 0; x < Zone.Width; x++)
                for (int y = 0; y < Zone.Height; y++)
                    if (visited[x, y]) count++;
            return count;
        }

        /// <summary>
        /// Create a player entity and place it in a zone at the given position.
        /// </summary>
        private Entity PlacePlayer(Zone zone, int x, int y)
        {
            var player = _factory.CreateEntity("Player");
            zone.AddEntity(player, x, y);
            return player;
        }

        // ================================================================
        // WorldMap (6 tests)
        // ================================================================

        [Test]
        public void WorldMap_ToZoneID_FormatsCorrectly()
        {
            string id = WorldMap.ToZoneID(5, 3);
            Assert.AreEqual("Overworld.5.3.0", id);
        }

        [Test]
        public void WorldMap_FromZoneID_ParsesCorrectly()
        {
            var (x, y, z) = WorldMap.FromZoneID("Overworld.5.3.0");
            Assert.AreEqual(5, x);
            Assert.AreEqual(3, y);
            Assert.AreEqual(0, z);
        }

        [Test]
        public void WorldMap_FromZoneID_LegacyFormat_DefaultsZ0()
        {
            var (x, y, z) = WorldMap.FromZoneID("Overworld.5.3");
            Assert.AreEqual(5, x);
            Assert.AreEqual(3, y);
            Assert.AreEqual(0, z);
        }

        [Test]
        public void WorldMap_FromZoneID_ParsesDepth()
        {
            var (x, y, z) = WorldMap.FromZoneID("Overworld.3.7.4");
            Assert.AreEqual(3, x);
            Assert.AreEqual(7, y);
            Assert.AreEqual(4, z);
        }

        [Test]
        public void WorldMap_IsOverworldZoneID_CorrectResults()
        {
            Assert.IsTrue(WorldMap.IsOverworldZoneID("Overworld.5.3.0"));
            Assert.IsTrue(WorldMap.IsOverworldZoneID("Overworld.5.3"));
            Assert.IsFalse(WorldMap.IsOverworldZoneID("CaveLevel_1"));
            Assert.IsFalse(WorldMap.IsOverworldZoneID(null));
        }

        [Test]
        public void WorldMap_GetAdjacentZoneID_ReturnsNeighbor()
        {
            string adjacent = WorldMap.GetAdjacentZoneID("Overworld.10.10.0", 1, 0);
            Assert.AreEqual("Overworld.11.10.0", adjacent);
        }

        [Test]
        public void WorldMap_GetAdjacentZoneID_PreservesZ()
        {
            string adjacent = WorldMap.GetAdjacentZoneID("Overworld.5.5.3", 1, 0);
            Assert.AreEqual("Overworld.6.5.3", adjacent);
        }

        [Test]
        public void WorldMap_GetAdjacentZoneID_NullAtWorldEdge()
        {
            string adjacent = WorldMap.GetAdjacentZoneID("Overworld.19.10.0", 1, 0);
            Assert.IsNull(adjacent);
        }

        [Test]
        public void WorldMap_GetZoneBelow_IncrementsZ()
        {
            string below = WorldMap.GetZoneBelow("Overworld.10.10.0");
            Assert.AreEqual("Overworld.10.10.1", below);
        }

        [Test]
        public void WorldMap_GetZoneAbove_DecrementsZ()
        {
            string above = WorldMap.GetZoneAbove("Overworld.5.5.3");
            Assert.AreEqual("Overworld.5.5.2", above);
        }

        [Test]
        public void WorldMap_GetZoneAbove_AtSurface_ReturnsNull()
        {
            string above = WorldMap.GetZoneAbove("Overworld.10.10.0");
            Assert.IsNull(above);
        }

        [Test]
        public void WorldMap_GetDepth_ReturnsZ()
        {
            Assert.AreEqual(0, WorldMap.GetDepth("Overworld.10.10.0"));
            Assert.AreEqual(4, WorldMap.GetDepth("Overworld.3.7.4"));
        }

        [Test]
        public void WorldMap_InBounds_CorrectForEdges()
        {
            var map = new WorldMap(1);
            Assert.IsTrue(map.InBounds(0, 0));
            Assert.IsTrue(map.InBounds(19, 19));
            Assert.IsFalse(map.InBounds(20, 0));
            Assert.IsFalse(map.InBounds(-1, 0));
        }

        // ================================================================
        // WorldGenerator (5 tests)
        // ================================================================

        [Test]
        public void WorldGenerator_Deterministic_SameSeedSameMap()
        {
            var map1 = WorldGenerator.Generate(42);
            var map2 = WorldGenerator.Generate(42);

            for (int x = 0; x < WorldMap.Width; x++)
            {
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    Assert.AreEqual(map1.Tiles[x, y], map2.Tiles[x, y],
                        $"Tile mismatch at ({x},{y})");
                }
            }
        }

        [Test]
        public void WorldGenerator_DifferentSeeds_DifferentPOIs()
        {
            // RE-BASELINED by Felling W0.6. This used to demand that two
            // seeds produce different TILES — true of a noise map, and
            // now false by design: the biome table is authored, so every
            // world has the same geography. What still varies is what
            // happens in it, so the invariant moves to the opportunistic
            // layer (lairs and merchant camps).
            var map1 = WorldGenerator.Generate(42);
            var map2 = WorldGenerator.Generate(43);

            bool anyDifferent = false;
            for (int x = 0; x < WorldMap.Width && !anyDifferent; x++)
            {
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    var a = map1.GetPOI(x, y);
                    var b = map2.GetPOI(x, y);
                    if ((a == null) != (b == null) ||
                        (a != null && b != null && a.Type != b.Type))
                    {
                        anyDifferent = true;
                        break;
                    }
                }
            }
            Assert.IsTrue(anyDifferent,
                "two seeds should still place lairs and camps differently");
        }

        [Test]
        public void WorldGenerator_CenterIsTheSpread()
        {
            // RE-BASELINED (W0.6): Sill stands in the Spread — recovered
            // river country, where the Felling is a children's story.
            var map = WorldGenerator.Generate(42);
            Assert.AreEqual(BiomeType.Spread, map.Tiles[10, 10]);
        }

        [Test]
        public void WorldGenerator_AllCanonBiomesPresent()
        {
            // RE-BASELINED (W0.6): the surface is the six Felling biomes.
            // The four legacy biomes are no longer PLACED on the
            // overworld — they remain live for underground zones,
            // villages, lairs and old saves.
            var map = WorldGenerator.Generate(42);
            var seen = new HashSet<BiomeType>();
            for (int x = 0; x < WorldMap.Width; x++)
                for (int y = 0; y < WorldMap.Height; y++)
                    seen.Add(map.Tiles[x, y]);

            foreach (var b in new[]
            {
                BiomeType.Spread, BiomeType.Sodden, BiomeType.Beating,
                BiomeType.Grovelands, BiomeType.Overwrit, BiomeType.Stump,
            })
                Assert.IsTrue(seen.Contains(b), $"{b} missing from the authored map");

            Assert.IsFalse(seen.Contains(BiomeType.Cave),
                "the prototype biomes are retired from the surface");
        }

        [Test]
        public void WorldGenerator_ValidTiles()
        {
            var map = WorldGenerator.Generate(42);
            var validValues = new HashSet<BiomeType>((BiomeType[])Enum.GetValues(typeof(BiomeType)));

            for (int x = 0; x < WorldMap.Width; x++)
            {
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    Assert.IsTrue(validValues.Contains(map.Tiles[x, y]),
                        $"Tile at ({x},{y}) has invalid BiomeType: {map.Tiles[x, y]}");
                }
            }
        }

        // ================================================================
        // ZoneTransitionSystem (10 tests)
        // ================================================================

        [Test]
        public void IsEdgeTransition_TrueWhenExitingEast()
        {
            Assert.IsTrue(ZoneTransitionSystem.IsEdgeTransition(79, 12, 1, 0));
        }

        [Test]
        public void IsEdgeTransition_TrueWhenExitingWest()
        {
            Assert.IsTrue(ZoneTransitionSystem.IsEdgeTransition(0, 12, -1, 0));
        }

        [Test]
        public void IsEdgeTransition_TrueWhenExitingNorth()
        {
            Assert.IsTrue(ZoneTransitionSystem.IsEdgeTransition(40, 0, 0, -1));
        }

        [Test]
        public void IsEdgeTransition_TrueWhenExitingSouth()
        {
            Assert.IsTrue(ZoneTransitionSystem.IsEdgeTransition(40, 24, 0, 1));
        }

        [Test]
        public void IsEdgeTransition_FalseForInteriorMove()
        {
            Assert.IsFalse(ZoneTransitionSystem.IsEdgeTransition(40, 12, 1, 0));
        }

        [Test]
        public void GetArrivalPosition_EastToWest()
        {
            // Qud wraps to exact opposite edge: East arrives at x=0
            var (x, y) = ZoneTransitionSystem.GetArrivalPosition(TransitionDirection.East, 79, 12);
            Assert.AreEqual(0, x);
            Assert.AreEqual(12, y);
        }

        [Test]
        public void GetArrivalPosition_WestToEast()
        {
            var (x, y) = ZoneTransitionSystem.GetArrivalPosition(TransitionDirection.West, 0, 12);
            Assert.AreEqual(79, x);
            Assert.AreEqual(12, y);
        }

        [Test]
        public void GetArrivalPosition_NorthToSouth()
        {
            var (x, y) = ZoneTransitionSystem.GetArrivalPosition(TransitionDirection.North, 40, 0);
            Assert.AreEqual(40, x);
            Assert.AreEqual(24, y);
        }

        [Test]
        public void GetArrivalPosition_SouthToNorth()
        {
            var (x, y) = ZoneTransitionSystem.GetArrivalPosition(TransitionDirection.South, 40, 24);
            Assert.AreEqual(40, x);
            Assert.AreEqual(0, y);
        }

        [Test]
        public void TransitionPlayer_Success()
        {
            var manager = CreateManager(42);
            string startID = "Overworld.10.10.0";
            Zone startZone = manager.GetZone(startID);

            // Place player on a passable interior cell
            int px = 40, py = 12;
            var player = PlacePlayer(startZone, px, py);

            var result = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, px, py,
                manager, manager.WorldMap);

            Assert.IsTrue(result.Success, result.ErrorReason ?? "Transition should succeed");
            Assert.IsNotNull(result.NewZone);
            Assert.AreEqual("Overworld.11.10.0", result.NewZone.ZoneID);
        }

        // ================================================================
        // Transition Integration (5 tests)
        // ================================================================

        [Test]
        public void TransitionPlayer_FailsAtWorldEdge()
        {
            var manager = CreateManager(42);
            string startID = "Overworld.19.10.0";
            Zone startZone = manager.GetZone(startID);

            var player = PlacePlayer(startZone, 79, 12);

            var result = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, 79, 12,
                manager, manager.WorldMap);

            Assert.IsFalse(result.Success);
        }

        [Test]
        public void TransitionPlayer_PlayerRemovedFromOldZone()
        {
            var manager = CreateManager(42);
            string startID = "Overworld.10.10.0";
            Zone startZone = manager.GetZone(startID);

            int px = 40, py = 12;
            var player = PlacePlayer(startZone, px, py);

            var result = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, px, py,
                manager, manager.WorldMap);

            Assert.IsTrue(result.Success, result.ErrorReason ?? "Transition should succeed");
            Assert.IsNull(startZone.GetEntityCell(player),
                "Player should be removed from old zone after transition");
        }

        [Test]
        public void TransitionPlayer_PlayerInNewZone()
        {
            var manager = CreateManager(42);
            string startID = "Overworld.10.10.0";
            Zone startZone = manager.GetZone(startID);

            int px = 40, py = 12;
            var player = PlacePlayer(startZone, px, py);

            var result = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, px, py,
                manager, manager.WorldMap);

            Assert.IsTrue(result.Success, result.ErrorReason ?? "Transition should succeed");
            Assert.IsNotNull(result.NewZone.GetEntityCell(player),
                "Player should be present in new zone after transition");
        }

        [Test]
        public void TransitionPlayer_FindsPassableCell()
        {
            // Use a zone manager and transition; even if the ideal arrival cell
            // is blocked by a wall, the system should spiral-search for a passable cell.
            var manager = CreateManager(42);
            string startID = "Overworld.10.10.0";
            Zone startZone = manager.GetZone(startID);

            // Place player near top-left (y=1) so arrival on the other side
            // is near the border where walls are likely.
            int px = 40, py = 1;
            var player = PlacePlayer(startZone, px, py);

            var result = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, px, py,
                manager, manager.WorldMap);

            // Should still succeed even if (1, 1) is a wall — the system searches nearby
            Assert.IsTrue(result.Success, result.ErrorReason ?? "Should find a passable cell even near border");
        }

        // ================================================================
        // F.2.7 — Party-member cross-zone transit (3 tests)
        // ================================================================

        [Test]
        public void TransitionPlayer_BringsPartyMembersAlong()
        {
            // F.2.7 regression: a follower in the same zone as the leader
            // must follow through the zone transition, not get left behind.
            // Surfaced in F.2.6 playtest — user reported "follower no
            // longer with me after I go to a different chunk".
            var manager = CreateManager(42);
            string startID = "Overworld.10.10.0";
            Zone startZone = manager.GetZone(startID);

            int px = 40, py = 12;
            var player = PlacePlayer(startZone, px, py);
            // Test's Creature blueprint doesn't include Brain; add it
            // manually so the player has a PartyMembers set to mutate.
            var playerBrain = new BrainPart();
            player.AddPart(playerBrain);
            playerBrain.CurrentZone = startZone;

            // Make a follower entity, register it in the leader's party,
            // and place it in the same zone.
            var follower = new Entity { ID = "follower", BlueprintName = "Test" };
            follower.Tags["Creature"] = "";
            var followerBrain = new BrainPart();
            follower.AddPart(followerBrain);
            startZone.AddEntity(follower, px + 1, py); // adjacent
            followerBrain.CurrentZone = startZone;
            playerBrain.PartyMembers.Add(follower);

            var result = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, px, py,
                manager, manager.WorldMap);

            Assert.IsTrue(result.Success, result.ErrorReason);
            Assert.IsNull(startZone.GetEntityCell(follower),
                "Follower must be removed from old zone — no orphan.");
            Assert.IsNotNull(result.NewZone.GetEntityCell(follower),
                "Follower must be present in the new zone.");
            Assert.AreSame(result.NewZone, followerBrain.CurrentZone,
                "Follower's BrainPart.CurrentZone updated to the new zone.");
        }

        [Test]
        public void TransitionPlayer_LeavesNonPartyMembersBehind()
        {
            // Counter-check: only PartyMembers come along. A neutral
            // bystander in the old zone stays there.
            var manager = CreateManager(42);
            string startID = "Overworld.10.10.0";
            Zone startZone = manager.GetZone(startID);

            int px = 40, py = 12;
            var player = PlacePlayer(startZone, px, py);
            var playerBrain = new BrainPart();
            player.AddPart(playerBrain);
            playerBrain.CurrentZone = startZone;

            var bystander = new Entity { ID = "bystander", BlueprintName = "Test" };
            bystander.Tags["Creature"] = "";
            var bystanderBrain = new BrainPart();
            bystander.AddPart(bystanderBrain);
            startZone.AddEntity(bystander, px + 1, py);
            bystanderBrain.CurrentZone = startZone;
            // NOT added to player's PartyMembers.

            var result = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, px, py,
                manager, manager.WorldMap);

            Assert.IsTrue(result.Success, result.ErrorReason);
            Assert.IsNotNull(startZone.GetEntityCell(bystander),
                "Non-PartyMember must NOT be teleported.");
            Assert.IsNull(result.NewZone.GetEntityCell(bystander),
                "Non-PartyMember must NOT appear in the new zone.");
        }

        [Test]
        public void TransitionPlayer_FollowerInOtherZone_NotDragged()
        {
            // Counter-check: a follower whose CurrentZone is NOT the old
            // zone (left behind earlier, recruited elsewhere) doesn't get
            // teleport-yanked when the leader transits a different zone.
            var manager = CreateManager(42);
            string startID = "Overworld.10.10.0";
            Zone startZone = manager.GetZone(startID);
            string otherID = "Overworld.5.5.0";
            Zone otherZone = manager.GetZone(otherID);

            int px = 40, py = 12;
            var player = PlacePlayer(startZone, px, py);
            var playerBrain = new BrainPart();
            player.AddPart(playerBrain);
            playerBrain.CurrentZone = startZone;

            // Follower lives in `otherZone`, not `startZone`.
            var follower = new Entity { ID = "remoteFollower", BlueprintName = "Test" };
            follower.Tags["Creature"] = "";
            var followerBrain = new BrainPart();
            follower.AddPart(followerBrain);
            otherZone.AddEntity(follower, 20, 20);
            followerBrain.CurrentZone = otherZone;
            playerBrain.PartyMembers.Add(follower);

            var result = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, px, py,
                manager, manager.WorldMap);

            Assert.IsTrue(result.Success);
            Assert.IsNotNull(otherZone.GetEntityCell(follower),
                "Remote-zone follower stays in their current zone.");
            Assert.AreSame(otherZone, followerBrain.CurrentZone,
                "Remote-zone follower's CurrentZone unchanged.");
        }

        [Test]
        public void TransitionPlayer_RoundTrip_ReturnsCachedZone()
        {
            var manager = CreateManager(42);
            string startID = "Overworld.10.10.0";
            Zone startZone = manager.GetZone(startID);

            int px = 40, py = 12;
            var player = PlacePlayer(startZone, px, py);

            // Transition east
            var result1 = ZoneTransitionSystem.TransitionPlayer(
                player, startZone, TransitionDirection.East, px, py,
                manager, manager.WorldMap);
            Assert.IsTrue(result1.Success, result1.ErrorReason ?? "First transition should succeed");

            Zone eastZone = result1.NewZone;

            // Transition back west
            var result2 = ZoneTransitionSystem.TransitionPlayer(
                player, eastZone, TransitionDirection.West, result1.NewPlayerX, result1.NewPlayerY,
                manager, manager.WorldMap);
            Assert.IsTrue(result2.Success, result2.ErrorReason ?? "Return transition should succeed");

            // The returned zone should be the same cached instance as the original start zone
            Assert.AreSame(startZone, result2.NewZone,
                "Going east then west should return the same cached zone instance");
        }

        // ================================================================
        // Biome Builders (8 tests)
        // ================================================================

        [Test]
        public void DesertBuilder_MostlyOpen()
        {
            var zone = RunBiomePipeline(new DesertBuilder(), seed: 42);
            int passable = CountPassableInterior(zone);
            int totalInterior = (Zone.Width - 2) * (Zone.Height - 2);

            float ratio = (float)passable / totalInterior;
            Assert.Greater(ratio, 0.60f,
                $"Desert should be mostly open; got {ratio:P0} passable ({passable}/{totalInterior})");
        }

        [Test]
        public void DesertBuilder_HasSand()
        {
            var zone = RunBiomePipeline(new DesertBuilder(), seed: 42);
            Assert.IsTrue(ZoneHasBlueprint(zone, "Sand"),
                "Desert zone should contain Sand entities");
        }

        [Test]
        public void JungleBuilder_HasGrassAndVines()
        {
            var zone = RunBiomePipeline(new JungleBuilder(), seed: 42);
            Assert.IsTrue(ZoneHasBlueprint(zone, "Grass"),
                "Jungle zone should contain Grass entities");
            Assert.IsTrue(ZoneHasBlueprint(zone, "VineWall"),
                "Jungle zone should contain VineWall entities");
        }

        [Test]
        public void JungleBuilder_ProducesPassableCells()
        {
            var zone = RunBiomePipeline(new JungleBuilder(), seed: 42);
            int passable = CountPassableInterior(zone);
            Assert.Greater(passable, 0,
                "Jungle should have some passable cells (not all walls)");
        }

        [Test]
        public void RuinsBuilder_HasStoneElements()
        {
            var zone = RunBiomePipeline(new RuinsBuilder(), seed: 42);
            Assert.IsTrue(ZoneHasBlueprint(zone, "StoneFloor"),
                "Ruins zone should contain StoneFloor entities");
            Assert.IsTrue(ZoneHasBlueprint(zone, "StoneWall"),
                "Ruins zone should contain StoneWall entities");
        }

        [Test]
        public void RuinsBuilder_HasOpenRooms()
        {
            var zone = RunBiomePipeline(new RuinsBuilder(), seed: 42);

            // Count contiguous passable cells in the interior.
            // Find the first passable cell and flood fill; rooms should have multiple cells.
            int startX = -1, startY = -1;
            for (int x = 1; x < Zone.Width - 1 && startX < 0; x++)
                for (int y = 1; y < Zone.Height - 1 && startX < 0; y++)
                    if (zone.GetCell(x, y).IsPassable())
                    { startX = x; startY = y; }

            Assert.Greater(startX, -1, "Should have at least one passable cell (a room)");

            int reachable = FloodFillCount(zone, startX, startY);
            // A room of minimum size 4x4 = 16 cells, but connectivity may vary.
            // Just assert that there's a contiguous region bigger than a trivial corridor.
            Assert.Greater(reachable, 5,
                "Ruins should have contiguous rooms with multiple passable cells");
        }

        [Test]
        public void BiomeBuilder_ProducesValidZones()
        {
            // All 3 biome builders should produce valid zones without border walls
            var desertZone = RunBiomePipeline(new DesertBuilder(), seed: 100);
            var jungleZone = RunBiomePipeline(new JungleBuilder(), seed: 100);
            var ruinsZone = RunBiomePipeline(new RuinsBuilder(), seed: 100);

            Assert.Greater(desertZone.EntityCount, 0, "Desert zone should have entities");
            Assert.Greater(jungleZone.EntityCount, 0, "Jungle zone should have entities");
            Assert.Greater(ruinsZone.EntityCount, 0, "Ruins zone should have entities");
        }

        [Test]
        public void BiomeBuilder_ConnectivityAfterFullPipeline()
        {
            // Run full pipelines (Border + Biome + Connectivity) and verify
            // that flood fill from a passable cell reaches most passable cells.
            IZoneBuilder[] builders = { new DesertBuilder(), new JungleBuilder(), new RuinsBuilder() };
            string[] names = { "Desert", "Jungle", "Ruins" };

            for (int i = 0; i < builders.Length; i++)
            {
                var zone = RunFullPipeline(builders[i], seed: 42);
                int totalPassable = CountPassableInterior(zone);

                // Find first passable cell
                int sx = -1, sy = -1;
                for (int x = 1; x < Zone.Width - 1 && sx < 0; x++)
                    for (int y = 1; y < Zone.Height - 1 && sx < 0; y++)
                        if (zone.GetCell(x, y).IsPassable())
                        { sx = x; sy = y; }

                Assert.Greater(sx, -1, $"{names[i]}: should have passable cells");

                int reachable = FloodFillCount(zone, sx, sy);

                // After connectivity pass, the majority of passable cells should be reachable.
                // Use a generous threshold since some edge cells may be isolated.
                float ratio = (float)reachable / totalPassable;
                Assert.Greater(ratio, 0.50f,
                    $"{names[i]}: flood fill should reach most passable cells; got {ratio:P0} ({reachable}/{totalPassable})");
            }
        }

        // ================================================================
        // OverworldZoneManager (5 tests)
        // ================================================================

        [Test]
        public void OverworldZoneManager_RoutesStumpBiome()
        {
            var manager = CreateManager(42);
            var worldMap = manager.WorldMap;

            // RE-BASELINED twice. W0.6 borrowed the cave generator
            // ("rock and fissure") — which the W6.2a probe measured at
            // ~86% wall and often uncrossable: not a playfield. Canon's
            // bands are walkable country, so the base is open stone
            // with outcrops, and the formation family carves the
            // identity into it. The routing proof is now "the zone is
            // rock-country you can WALK": stone outcrops exist AND the
            // chunk is crossable.
            (int x, int y)? stumpPos = null;
            for (int y = 0; y < WorldMap.Height && stumpPos == null; y++)
            {
                for (int x = 0; x < WorldMap.Width && stumpPos == null; x++)
                {
                    if (worldMap.GetBiome(x, y) == BiomeType.Stump && !worldMap.HasPOI(x, y))
                        stumpPos = (x, y);
                }
            }
            Assert.IsNotNull(stumpPos, "Expected at least one Stump-biome tile without a POI.");

            string stumpID = WorldMap.ToZoneID(stumpPos.Value.x, stumpPos.Value.y);
            Zone zone = manager.GetZone(stumpID);
            Assert.IsNotNull(zone);

            FormationReachability.FloodFromWest(zone, out bool crossed);
            Assert.IsTrue(crossed, "the mountain is walkable country");
            // Cold-eye 🟡: crossability ALONE does not prove routing —
            // misroute the Stump to any walkable pipeline (or delete
            // its case and fall to the cave default) and a
            // crossable-only pin stays green, while
            // StumpFormationTests already covers crossability. Every
            // sibling routing pin asserts a pipeline-specific
            // blueprint; this one does again.
            Assert.IsTrue(ZoneHasBlueprint(zone, "TepuiStone"),
                "Stump zones are floored in the mountain's own stone");
        }

        [Test]
        public void OverworldZoneManager_RoutesBeatingBiome()
        {
            var manager = CreateManager(42);
            var worldMap = manager.WorldMap;

            // RE-BASELINED (W0.6): the Beating is the authored
            // wasteland; it borrows the sand palette for now.
            string desertID = null;
            for (int x = 0; x < WorldMap.Width; x++)
            {
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    if (worldMap.GetBiome(x, y) == BiomeType.Beating)
                    {
                        desertID = WorldMap.ToZoneID(x, y);
                        break;
                    }
                }
                if (desertID != null) break;
            }
            Assert.IsNotNull(desertID, "the authored map must contain the Beating");

            Zone zone = manager.GetZone(desertID);
            Assert.IsNotNull(zone);
            Assert.IsTrue(ZoneHasBlueprint(zone, "Sand"),
                "Desert zone should contain Sand entities");
        }

        [Test]
        public void OverworldZoneManager_CachesZones()
        {
            var manager = CreateManager(42);
            string zoneID = "Overworld.10.10.0";

            Zone zone1 = manager.GetZone(zoneID);
            Zone zone2 = manager.GetZone(zoneID);

            Assert.AreSame(zone1, zone2,
                "Getting the same zone ID twice should return the same cached instance");
        }

        [Test]
        public void OverworldZoneManager_DeterministicPerSeed()
        {
            var manager1 = CreateManager(42);
            var manager2 = CreateManager(42);

            // Compare world maps
            for (int x = 0; x < WorldMap.Width; x++)
            {
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    Assert.AreEqual(
                        manager1.WorldMap.Tiles[x, y],
                        manager2.WorldMap.Tiles[x, y],
                        $"World map tile mismatch at ({x},{y})");
                }
            }
        }

        [Test]
        public void OverworldZoneManager_FallbackForNonOverworld()
        {
            var manager = CreateManager(42);
            Zone zone = manager.GetZone("CaveLevel_1");

            Assert.IsNotNull(zone, "Non-overworld zone IDs should still produce a zone via fallback");
            Assert.AreEqual("CaveLevel_1", zone.ZoneID);
        }

        // ================================================================
        // Blueprint + Population (2 tests)
        // ================================================================

        [Test]
        public void NewBlueprintsLoad()
        {
            string[] blueprintNames = {
                "Sand", "Grass", "StoneFloor", "StoneWall",
                "SandstoneWall", "VineWall", "Tree", "Rock",
                "Stalagmite", "MarlbackGleaner", "MarlbackTunnelguard",
                "LeatherArmor", "LongSword"
            };

            foreach (var name in blueprintNames)
            {
                var entity = _factory.CreateEntity(name);
                Assert.IsNotNull(entity, $"Factory should create entity from blueprint '{name}'");
                Assert.AreEqual(name, entity.BlueprintName);
            }
        }

        [Test]
        public void PopulationTables_ReturnEntries()
        {
            var rng = new System.Random(42);

            var desertEntries = PopulationTable.DesertTier1().Roll(rng);
            Assert.Greater(desertEntries.Count, 0,
                "DesertTier1 population table should return non-empty entries");

            var jungleEntries = PopulationTable.JungleTier1().Roll(rng);
            Assert.Greater(jungleEntries.Count, 0,
                "JungleTier1 population table should return non-empty entries");

            var ruinsEntries = PopulationTable.RuinsTier1().Roll(rng);
            Assert.Greater(ruinsEntries.Count, 0,
                "RuinsTier1 population table should return non-empty entries");
        }

        [Test]
        public void PopulationTables_Tier2_ReturnEntries()
        {
            var rng = new System.Random(42);

            var caveTier2 = PopulationTable.CaveTier2().Roll(rng);
            Assert.Greater(caveTier2.Count, 0, "CaveTier2 should return entries");

            var desertTier2 = PopulationTable.DesertTier2().Roll(rng);
            Assert.Greater(desertTier2.Count, 0, "DesertTier2 should return entries");

            var jungleTier2 = PopulationTable.JungleTier2().Roll(rng);
            Assert.Greater(jungleTier2.Count, 0, "JungleTier2 should return entries");

            var ruinsTier2 = PopulationTable.RuinsTier2().Roll(rng);
            Assert.Greater(ruinsTier2.Count, 0, "RuinsTier2 should return entries");
        }

        [Test]
        public void PopulationTables_GetBiomeTable_ReturnsTier1ForLowTier()
        {
            var table = PopulationTable.GetBiomeTable(BiomeType.Cave, 1);
            Assert.AreEqual("CaveTier1", table.Name);
        }

        [Test]
        public void PopulationTables_GetBiomeTable_ReturnsTier2ForHighTier()
        {
            var table = PopulationTable.GetBiomeTable(BiomeType.Cave, 2);
            Assert.AreEqual("CaveTier2", table.Name);
        }

        [Test]
        public void PopulationTables_LairGuards_ReturnEntries()
        {
            var rng = new System.Random(42);
            var biomes = (BiomeType[])Enum.GetValues(typeof(BiomeType));
            foreach (var biome in biomes)
            {
                var guards = PopulationTable.LairGuards(biome).Roll(rng);
                Assert.Greater(guards.Count, 0,
                    $"LairGuards({biome}) should return non-empty entries");
            }
        }

        [Test]
        public void PopulationTables_VillageDecor_ReturnEntries()
        {
            var rng = new System.Random(42);
            var decor = PopulationTable.VillageDecor().Roll(rng);
            Assert.Greater(decor.Count, 0, "VillageDecor should return entries");
        }

        // ================================================================
        // POI System (5 tests)
        // ================================================================

        [Test]
        public void POI_SetAndRetrieve()
        {
            var map = new WorldMap(1);
            var poi = new PointOfInterest(POIType.Village, "TestVillage", "Villagers", 1);
            map.SetPOI(5, 5, poi);

            var retrieved = map.GetPOI(5, 5);
            Assert.IsNotNull(retrieved);
            Assert.AreEqual(POIType.Village, retrieved.Type);
            Assert.AreEqual("TestVillage", retrieved.Name);
            Assert.AreEqual("Villagers", retrieved.Faction);
        }

        [Test]
        public void POI_Null_WhenNone()
        {
            var map = new WorldMap(1);
            Assert.IsNull(map.GetPOI(3, 3));
            Assert.IsFalse(map.HasPOI(3, 3));
        }

        [Test]
        public void POI_HasPOI_TrueWhenSet()
        {
            var map = new WorldMap(1);
            map.SetPOI(7, 7, new PointOfInterest(POIType.Lair, "TestLair"));
            Assert.IsTrue(map.HasPOI(7, 7));
        }

        [Test]
        public void WorldGenerator_CenterHasVillage()
        {
            var map = WorldGenerator.Generate(42);
            int cx = WorldMap.Width / 2;
            int cy = WorldMap.Height / 2;

            Assert.IsTrue(map.HasPOI(cx, cy), "Center tile should have a POI");
            var poi = map.GetPOI(cx, cy);
            Assert.AreEqual(POIType.Village, poi.Type, "Center POI should be a village");
        }

        [Test]
        public void WorldGenerator_POIsSpacedApart()
        {
            var map = WorldGenerator.Generate(42);
            var poiPositions = new List<(int x, int y)>();

            for (int x = 0; x < WorldMap.Width; x++)
            {
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    if (map.HasPOI(x, y))
                        poiPositions.Add((x, y));
                }
            }

            Assert.Greater(poiPositions.Count, 3, "Should have multiple POIs");

            // Check that no two POIs are on the same tile
            var unique = new HashSet<(int, int)>(poiPositions);
            Assert.AreEqual(poiPositions.Count, unique.Count, "Each POI should be on a unique tile");
        }

        // ================================================================
        // Village & Lair Builders (4 tests)
        // ================================================================

        [Test]
        public void VillageBuilder_ProducesPassableCells()
        {
            var poi = new PointOfInterest(POIType.Village, "TestVillage", "Villagers", 1);
            var zone = RunBiomePipeline(new VillageBuilder(BiomeType.Cave, poi), seed: 42);
            int passable = CountPassableInterior(zone);
            Assert.Greater(passable, 100,
                "Village should have lots of open passable cells");
        }

        [Test]
        public void VillageBuilder_HasBuildingWalls()
        {
            var poi = new PointOfInterest(POIType.Village, "TestVillage", "Villagers", 1);
            var zone = RunBiomePipeline(new VillageBuilder(BiomeType.Cave, poi), seed: 42);
            Assert.IsTrue(ZoneHasBlueprint(zone, "Wall"),
                "Village should contain building walls");
        }

        [Test]
        public void LairBuilder_ProducesPassableCells()
        {
            var poi = new PointOfInterest(POIType.Lair, "TestLair", null, 1, "MarlbackScrabbler");
            var zone = RunBiomePipeline(new LairBuilder(BiomeType.Cave, poi), seed: 42);
            int passable = CountPassableInterior(zone);
            Assert.Greater(passable, 20,
                "Lair should have passable cells (boss chamber + side rooms)");
        }

        [Test]
        public void LairBuilder_PlacesBoss()
        {
            var poi = new PointOfInterest(POIType.Lair, "TestLair", null, 1, "MarlbackScrabbler");
            var zone = RunBiomePipeline(new LairBuilder(BiomeType.Cave, poi), seed: 42);
            Assert.IsTrue(ZoneHasBlueprint(zone, "MarlbackScrabbler"),
                "Lair should contain the boss entity");
        }
    }
}
