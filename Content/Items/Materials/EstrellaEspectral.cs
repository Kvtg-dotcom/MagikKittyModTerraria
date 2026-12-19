using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MagikKittyMod.Content.Items.Materials
{
	// Material para el accesorio de Kitty (junto a una Cruz de Hardmode).
	public class EstrellaEspectral : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 30;
			Item.maxStack = 9999;
			Item.value = Item.sellPrice(gold: 1, silver: 50);
			Item.rare = ItemRarityID.Orange;
		}

		// Se ve a pleno brillo y ilumina un poco cuando esta tirada en el suelo.
		public override Color? GetAlpha(Color lightColor) => Color.White;

		public override void PostUpdate()
		{
			Lighting.AddLight(Item.Center, 0.55f, 0.35f, 0.9f);
		}

		public override void AddRecipes()
		{
			// Receta principal: 20 barras de meteorito, 5 cristales de mana y 5 escamas sombrias.
			CreateRecipe()
				.AddIngredient(ItemID.MeteoriteBar, 20)
				.AddIngredient(ItemID.ManaCrystal, 5)
				.AddIngredient(ItemID.ShadowScale, 10)
				.AddTile(TileID.Anvils)
				.Register();

			// Variante para mundos con Carmesi: ahi no hay Escamas Sombrias (son de la
			// Corrupcion), asi que se sustituyen por Muestras de Tejido. Borra esta receta
			// si quieres que solo se pueda fabricar con las escamas.
			CreateRecipe()
				.AddIngredient(ItemID.MeteoriteBar, 20)
				.AddIngredient(ItemID.ManaCrystal, 5)
				.AddIngredient(ItemID.TissueSample, 10)
				.AddTile(TileID.Anvils)
				.Register();
		}
	}
}