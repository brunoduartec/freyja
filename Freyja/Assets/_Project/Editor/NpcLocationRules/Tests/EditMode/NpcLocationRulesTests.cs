using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.NpcLocations;
using NUnit.Framework;

namespace Freyja.NpcLocations.Tests
{
    public sealed class NpcLocationRulesTests
    {
        private static NpcLocationSample Ok(string id) => new NpcLocationSample
        {
            PointId = id, Registered = true, OnNavMesh = true, InNetwork = true, PathComplete = true, NavMeshDistance = 0.1f,
        };

        [Test]
        public void ExpectedIdsCoverSeventeenConstructionsThreeBeachPointsAndWell()
        {
            var ids = NpcLocationRules.ExpectedPointIds();
            Assert.AreEqual(21, ids.Count);
            Assert.AreEqual(17, NpcLocationRules.Constructions.Count);
            Assert.AreEqual(17, ids.Count(id => id.StartsWith("front_", StringComparison.Ordinal)));
            CollectionAssert.Contains(ids, "front_L4");
            CollectionAssert.Contains(ids, "front_venda");
            CollectionAssert.Contains(ids, "front_oficina");
            CollectionAssert.Contains(ids, "front_salao");
            CollectionAssert.Contains(ids, "front_igreja");
            CollectionAssert.Contains(ids, "front_armazem_cais");
            CollectionAssert.AreEquivalent(new[] { "beach_west", "beach_center", "beach_east" }, NpcLocationRules.BeachPointIds);
            CollectionAssert.Contains(ids, "well_water");
            Assert.AreEqual(ids.Count, ids.Distinct().Count());
        }

        [Test]
        public void ConstructionRegionsFollowHomeAndServiceRule()
        {
            var b1 = NpcLocationRules.FindConstruction("B1");
            var l4 = NpcLocationRules.FindConstruction("L4 — casa isolada");
            var igreja = NpcLocationRules.FindConstruction("Igreja");
            Assert.AreEqual("front_B1", b1.PointId);
            Assert.AreEqual("home_B1", b1.RegionId);
            Assert.AreEqual("front_L4", l4.PointId);
            Assert.AreEqual("home_L4", l4.RegionId);
            Assert.AreEqual("front_igreja", igreja.PointId);
            Assert.AreEqual("service_igreja", igreja.RegionId);
            Assert.IsNull(NpcLocationRules.FindConstruction("Bento Nogueira"));
        }

        [Test]
        public void ValidPointsProduceNoDiagnostics()
        {
            var ids = NpcLocationRules.ExpectedPointIds();
            var samples = ids.Select(Ok).ToList();
            Assert.IsEmpty(NpcLocationRules.Validate(samples, ids));
        }

        [Test]
        public void MissingPointIsReportedWithoutInventingPosition()
        {
            var ids = NpcLocationRules.ExpectedPointIds();
            var samples = ids.Where(id => id != "front_igreja").Select(Ok).ToList();
            var diagnostics = NpcLocationRules.Validate(samples, ids);
            Assert.AreEqual(1, diagnostics.Count);
            Assert.AreEqual("front_igreja", diagnostics[0].PointId);
            Assert.AreEqual(NpcLocationSeverity.Error, diagnostics[0].Severity);
            StringAssert.Contains("sem ponto", diagnostics[0].Message);
        }

        [Test]
        public void PointOutsideNavMeshIsDiagnosed()
        {
            var samples = new List<NpcLocationSample> { Ok("well_water") };
            samples[0].OnNavMesh = false;
            var diagnostics = NpcLocationRules.Validate(samples, new[] { "well_water" });
            Assert.AreEqual(1, diagnostics.Count);
            StringAssert.Contains("NavMesh", diagnostics[0].Message);
        }

        [Test]
        public void PointOutsideNetworkIsDiagnosed()
        {
            var sample = Ok("beach_west");
            sample.InNetwork = false;
            var diagnostics = NpcLocationRules.Validate(new[] { sample }, new[] { "beach_west" });
            Assert.AreEqual(1, diagnostics.Count);
            StringAssert.Contains("rede de waypoints", diagnostics[0].Message);
        }

        [Test]
        public void PointWithoutPathFromLargoIsDiagnosed()
        {
            var sample = Ok("front_venda");
            sample.PathComplete = false;
            var diagnostics = NpcLocationRules.Validate(new[] { sample }, new[] { "front_venda" });
            Assert.AreEqual(1, diagnostics.Count);
            StringAssert.Contains("square_largo", diagnostics[0].Message);
        }

        [Test]
        public void FarFromNavMeshIsWarningNotError()
        {
            var sample = Ok("front_L4");
            sample.NavMeshDistance = 2.5f;
            var diagnostics = NpcLocationRules.Validate(new[] { sample }, new[] { "front_L4" });
            Assert.AreEqual(1, diagnostics.Count);
            Assert.AreEqual(NpcLocationSeverity.Warning, diagnostics[0].Severity);
            StringAssert.Contains("revisar", diagnostics[0].Message);
        }

        [Test]
        public void KindMapsFrontBeachWellHomeSquarePierAndOther()
        {
            Assert.AreEqual("front", NpcLocationRules.KindFor("front_igreja", "service_igreja"));
            Assert.AreEqual("beach", NpcLocationRules.KindFor("beach_center", "beach"));
            Assert.AreEqual("beach", NpcLocationRules.KindFor("beach_east_path", "beach"));
            Assert.AreEqual("well", NpcLocationRules.KindFor("well_water", "well"));
            Assert.AreEqual("home", NpcLocationRules.KindFor("world_ivo_home", "home_ivo"));
            Assert.AreEqual("square", NpcLocationRules.KindFor("square_largo", "village_square"));
            Assert.AreEqual("pier", NpcLocationRules.KindFor("pier_fishing_point", "pier"));
            Assert.AreEqual("other", NpcLocationRules.KindFor("misc_point", "misc"));
        }

        [Test]
        public void LabelsAreReadableForConstructionsAndBeach()
        {
            Assert.AreEqual("Igreja · frente", NpcLocationRules.LabelFor("front_igreja"));
            Assert.AreEqual("Venda · frente", NpcLocationRules.LabelFor("front_venda"));
            Assert.AreEqual("Casa isolada L4 · frente", NpcLocationRules.LabelFor("front_L4"));
            Assert.AreEqual("Praia · oeste", NpcLocationRules.LabelFor("beach_west"));
            Assert.AreEqual("Poço · água", NpcLocationRules.LabelFor("well_water"));
            Assert.AreEqual("unknown_id", NpcLocationRules.LabelFor("unknown_id"));
        }

        [Test]
        public void ExportJsonHasSchemaVersionOneAndSortedEntries()
        {
            var records = new[]
            {
                new NpcLocationRecord { PointId = "well_water", RegionId = "well" },
                new NpcLocationRecord { PointId = "front_igreja", RegionId = "service_igreja" },
                new NpcLocationRecord { PointId = "beach_west", RegionId = "beach" },
            };
            var json = NpcLocationRules.BuildExportJson("Ilha_Principal", new DateTime(2026, 12, 1, 12, 30, 0, DateTimeKind.Utc), records);
            var file = UnityEngine.JsonUtility.FromJson<NpcLocationExportFile>(json);
            Assert.AreEqual(1, file.schemaVersion);
            Assert.AreEqual("Ilha_Principal", file.sceneName);
            Assert.AreEqual("2026-12-01T12:30:00Z", file.exportedAtUtc);
            Assert.AreEqual(3, file.locations.Count);
            Assert.AreEqual("beach_west", file.locations[0].id);
            Assert.AreEqual("beach", file.locations[0].kind);
            Assert.AreEqual("front_igreja", file.locations[1].id);
            Assert.AreEqual("front", file.locations[1].kind);
            Assert.AreEqual("Igreja · frente", file.locations[1].label);
            Assert.AreEqual("service_igreja", file.locations[1].regionId);
            Assert.AreEqual("well_water", file.locations[2].id);
            StringAssert.Contains("\"locations\"", json);
        }

        [Test]
        public void ExportJsonSkipsRecordsWithoutId()
        {
            var json = NpcLocationRules.BuildExportJson("Ilha_Principal", DateTime.UtcNow, new[]
            {
                new NpcLocationRecord { PointId = "", RegionId = "beach" },
                null,
            });
            var file = UnityEngine.JsonUtility.FromJson<NpcLocationExportFile>(json);
            Assert.AreEqual(0, file.locations.Count);
        }
    }
}
