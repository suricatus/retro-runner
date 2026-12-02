using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RetroRunner.Progression;
using RetroRunner.World;
using UnityEngine;

namespace RetroRunner.Tests
{
    public class ItemCatalogTests
    {
        [Test]
        public void KeysAreUniqueAndFindReturnsEachItem()
        {
            var keys = new HashSet<string>();
            foreach (var item in ItemCatalog.Items)
            {
                Assert.IsTrue(keys.Add(item.Key), item.Key);
                Assert.AreSame(item, ItemCatalog.Find(item.Key));
                Assert.AreSame(item, ItemCatalog.Find(item.Slot, item.Id));
            }

            Assert.IsNull(ItemCatalog.Find("spoiler.nope"));
            Assert.IsNull(ItemCatalog.Find(""));
            Assert.IsNull(ItemCatalog.Find(null));
            Assert.IsNull(ItemCatalog.Find(ItemSlot.Wheels, "wing"));
        }

        [Test]
        public void EachSlotStartsWithAFreeDefaultAndSellsTheRest()
        {
            foreach (ItemSlot slot in System.Enum.GetValues(typeof(ItemSlot)))
            {
                var items = ItemCatalog.ForSlot(slot);
                Assert.GreaterOrEqual(items.Count, 4, slot.ToString());
                Assert.AreSame(items[0], ItemCatalog.DefaultFor(slot));
                Assert.IsTrue(items[0].IsDefault, slot.ToString());
                Assert.AreEqual(0, items[0].Price, slot.ToString());

                foreach (var item in items.Skip(1))
                {
                    Assert.IsFalse(item.IsDefault, item.Key);
                    Assert.Greater(item.Price, 0, item.Key);
                    Assert.AreEqual(slot, item.Slot, item.Key);
                }
            }
        }

        [Test]
        public void TabsCoverEveryCarSlotOnce()
        {
            var tabs = ItemCatalog.LightSlots.Concat(ItemCatalog.PartSlots).ToList();
            CollectionAssert.AreEquivalent(ItemCatalog.CarSlots, tabs);
            CollectionAssert.AllItemsAreUnique(tabs);
            CollectionAssert.DoesNotContain(tabs, ItemSlot.Scenery);
            Assert.IsFalse(ItemCatalog.DefaultFor(ItemSlot.Scenery).IsCarPart);
        }

        [Test]
        public void LightColorsParse()
        {
            foreach (var item in ItemCatalog.Items)
            {
                if (item.Hex != null)
                    Assert.IsTrue(ColorUtility.TryParseHtmlString(item.Hex, out _), item.Key);
            }

            // Toda lanterna e todo farol têm cor; o neon de baixo só não tem no "nenhum" e no arco-íris.
            Assert.IsTrue(ItemCatalog.ForSlot(ItemSlot.Taillights).All(i => i.Hex != null));
            Assert.IsTrue(ItemCatalog.ForSlot(ItemSlot.Headlights).All(i => i.Hex != null));
            var noColor = ItemCatalog.ForSlot(ItemSlot.Underglow).Where(i => i.Hex == null).Select(i => i.Id);
            CollectionAssert.AreEquivalent(new[] { "none", "rainbow" }, noColor);
        }

        [Test]
        public void EverySceneryHasAStyle()
        {
            foreach (var item in ItemCatalog.ForSlot(ItemSlot.Scenery))
            {
                var style = SceneryStyle.Create(item.Id);
                Assert.AreEqual(item.Id, style.Id);
                Assert.IsNotNull(style.Road);
                Assert.IsNotNull(style.Sky);
            }

            Assert.AreEqual("city", SceneryStyle.Create("unknown").Id);
        }

        [Test]
        public void LoadoutReplacesOnlyTheGivenSlot()
        {
            var car = CarCatalog.FindCar("spark");
            var stock = CarLoadout.Stock(car);
            Assert.AreEqual(car.DefaultPaintId, stock.Paint.Id);
            foreach (var slot in ItemCatalog.CarSlots)
                Assert.AreSame(ItemCatalog.DefaultFor(slot), stock[slot]);

            var wing = ItemCatalog.Find("spoiler.wing");
            var withWing = stock.With(wing);
            Assert.AreSame(wing, withWing[ItemSlot.Spoiler]);
            Assert.AreSame(ItemCatalog.DefaultFor(ItemSlot.Spoiler), stock[ItemSlot.Spoiler], "o original não muda");
            Assert.IsFalse(withWing.SamePartsAs(stock));

            var gold = withWing.WithPaint(CarCatalog.FindPaint("gold"));
            Assert.IsTrue(gold.SamePartsAs(withWing), "a cor não conta como peça");

            // Cenário e item de outra vaga não entram no carro.
            var scenery = stock.With(ItemCatalog.Find("scenery.neon"));
            Assert.IsTrue(scenery.SamePartsAs(stock));
            stock[ItemSlot.Wheels] = wing;
            Assert.AreSame(ItemCatalog.DefaultFor(ItemSlot.Wheels), stock[ItemSlot.Wheels]);
        }
    }
}
