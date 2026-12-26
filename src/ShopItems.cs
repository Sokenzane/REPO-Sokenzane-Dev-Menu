using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DevHub
{
    /// <summary>
    /// Draws the shop's items again without leaving the shop. The game destroys the spots of the shelves once
    /// they are filled, so they are remembered then, put back, and filled by the game's own draw.
    /// </summary>
    internal static class ShopItems
    {
        struct Spot
        {
            public SemiFunc.itemVolume Size;
            public SemiFunc.itemSecretShopType Secret;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        static readonly List<Spot> Spots = new List<Spot>();
        static LevelGenerator _shop; // the visit the spots belong to
        static bool _drawing;

        public static void Patch(Harmony h) =>
            h.Patch(AccessTools.Method(typeof(PunManager), nameof(PunManager.ShopPopulateItemVolumes), new[] { typeof(List<PunManager.ItemSpawn>) }),
                prefix: new HarmonyMethod(typeof(ShopItems), nameof(Remember)));

        // Before the shelves are filled, and their spots destroyed.
        static void Remember()
        {
            try
            {
                if (_drawing || !SemiFunc.RunIsShop() || SemiFunc.IsNotMasterClient()) return;
                Spots.Clear();
                _shop = LevelGenerator.Instance;
                var shop = ShopManager.instance;
                foreach (var v in shop.itemVolumes.Concat(shop.secretItemVolumes.Values.SelectMany(l => l)))
                    if (v) Spots.Add(new Spot { Size = v.itemVolume, Secret = v.itemSecretShopType, Position = v.transform.position, Rotation = v.transform.rotation });
            }
            catch (Exception e) { Plugin.Log.LogWarning("Shop spots not remembered: " + e.Message); }
        }

        /// <summary>Why the items can't be drawn again right now, or null.</summary>
        public static string Blocked()
        {
            if (!GameManager.instance || !RunManager.instance || !LevelGenerator.Instance || !GameDirector.instance || !PlayerAvatar.instance || !SemiFunc.RunIsShop()
                || !LevelGenerator.Instance.Generated || GameDirector.instance.currentState != GameDirector.gameState.Main)
                return Lang.T("Only inside the shop.", "Seulement dans le magasin.");
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return Lang.T("Host only.", "Hôte seulement.");
            if (_drawing) return Lang.T("The items are on their way.", "Les objets arrivent.");
            if (Spots.Count == 0 || _shop != LevelGenerator.Instance) return Lang.T("Not in this shop: come back at the next visit.", "Pas dans ce magasin : reviens à la prochaine visite.");
            if (Object.FindObjectsByType<ExtractionPoint>(FindObjectsSortMode.None).Any(p => p.StateIs(ExtractionPoint.State.Warning) || p.StateIs(ExtractionPoint.State.Extracting)))
                return Lang.T("Wait for the purchase to end.", "Attends la fin de l'achat.");
            return null;
        }

        /// <summary>Replaces every item for sale with a new draw. An item in someone's inventory stays there.</summary>
        public static bool Reroll()
        {
            if (Blocked() != null) return false;
            _drawing = true;
            foreach (var item in ForSale().ToList())
            {
                var body = item.GetComponent<PhysGrabObject>();
                if (body) body.DestroyPhysGrabObject();
            }
            Plugin.Host.StartCoroutine(Draw(LevelGenerator.Instance));
            return true;
        }

        /// <summary>How many items are for sale, or null outside the shop.</summary>
        public static string Status()
        {
            if (!RunManager.instance || !LevelGenerator.Instance || !SemiFunc.RunIsShop()) return null;
            int count = ForSale().Count();
            return Lang.T($"Items for sale: {count}.", $"Objets en vente : {count}.");
        }

        static IEnumerable<ItemAttributes> ForSale() => Object.FindObjectsByType<ItemAttributes>(FindObjectsSortMode.None).Where(i =>
        {
            var pocket = i.shopItem ? i.GetComponent<ItemEquippable>() : null;
            return i.shopItem && !(pocket && pocket.IsEquipped());
        });

        static IEnumerator Draw(LevelGenerator shop)
        {
            try
            {
                yield return null; // the old items are only gone on the next frame
                yield return null;
                if (!shop || LevelGenerator.Instance != shop) yield break;
                foreach (var spot in Spots)
                {
                    var go = new GameObject("Item Volume");
                    go.transform.SetPositionAndRotation(spot.Position, spot.Rotation);
                    var volume = go.AddComponent<ItemVolume>();
                    volume.itemVolume = spot.Size;
                    volume.itemSecretShopType = spot.Secret;
                }
                ShopManager.instance.ShopInitialize();
                SemiFunc.ShopUpdateCost(); // empties the list and the total on everyone's screen
                yield return new WaitForSeconds(.5f); // they set themselves up a moment after they appear
                Plugin.Log.LogInfo($"Shop drawn again, {Spots.Count} spots: {string.Join(", ", ForSale().Select(i => i.itemName).OrderBy(n => n))}.");
            }
            finally { _drawing = false; }
        }
    }
}
