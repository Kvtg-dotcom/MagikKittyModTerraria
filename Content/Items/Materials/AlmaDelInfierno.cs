using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MagikKittyMod.Content.Items.Materials
{
	// Material que sueltan los enemigos del Inframundo (10% de probabilidad).
	// Se usa para fabricar la Esencia del Limbo (ver AlmaDelInfiernoDrops.cs).
	public class AlmaDelInfierno : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 22;
			Item.height = 28;
			Item.maxStack = 9999;
			Item.value = Item.sellPrice(silver: 20);
			Item.rare = ItemRarityID.Orange;
		}

		// Se ve a pleno brillo y ilumina un poco cuando esta tirada en el suelo.
		public override Color? GetAlpha(Color lightColor) => Color.White;

		public override void PostUpdate()
		{
			Lighting.AddLight(Item.Center, 0.8f, 0.3f, 0.1f);
		}
	}
}