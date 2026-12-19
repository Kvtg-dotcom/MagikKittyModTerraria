using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;
using MagikKittyMod.Content.Items.Materials;

namespace MagikKittyMod.Content.Items.Accessories
{
	// Accesorio inspirado en los "discos de paso" (stepping discs) de Illyana
	// Rasputin / Magik. La lógica de la habilidad vive en MagikKittyPlayer;
	// aquí solo marcamos que el jugador lleva el accesorio puesto.
	public class MagikPortalAccessory : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 28;
			Item.accessory = true;
			Item.value = Item.sellPrice(gold: 50);
			Item.rare = ItemRarityID.LightRed;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<MagikKittyPlayer>().magikAccessoryEquipped = true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<EsenciaDelLimbo>(), 2)
				.AddIngredient(ItemID.HellstoneBar, 20)
				.AddTile(TileID.Hellforge)
				.Register();
		}
	}
}
