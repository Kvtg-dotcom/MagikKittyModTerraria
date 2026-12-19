using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MagikKittyMod.Content.Items.Materials
{
	// Material para el accesorio de Magik: se necesitan 2 por accesorio.
	public class EsenciaDelLimbo : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 26;
			Item.height = 28;
			Item.maxStack = 9999;
			Item.value = Item.sellPrice(gold: 1);
			Item.rare = ItemRarityID.Orange;
		}

		// Se ve a pleno brillo y ilumina un poco cuando esta tirada en el suelo.
		public override Color? GetAlpha(Color lightColor) => Color.White;

		public override void PostUpdate()
		{
			Lighting.AddLight(Item.Center, 0.9f, 0.6f, 0.15f);
		}

		public override void AddRecipes()
		{
			// Cada esencia: 5 Pociones de Retorno + 3 Almas del Infierno.
			CreateRecipe()
				.AddIngredient(ItemID.PotionOfReturn, 5)
				.AddIngredient(ModContent.ItemType<AlmaDelInfierno>(), 3)
				.AddTile(TileID.Hellforge)
				.Register();
		}
	}
}