using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Content.Projectiles;
using MagikKittyMod.Content.Items.Materials;

namespace MagikKittyMod.Content.Items.Weapons
{
	// La "Alma-Espada" (Soulsword), el arma característica de Magik en los
	// cómics de Marvel. Es una espada de mano a mano que además dispara una
	// hoja espectral al golpear, como las clásicas "espadas encantadas".
	//
	// Nota: el usuario no especificó receta ni estadísticas exactas para la
	// espada, así que se han elegido valores razonables de nivel medio/alto
	// (post-Skeletron / pre-Hardmode avanzado). Se pueden ajustar libremente
	// cambiando los números de abajo.
	public class Soulsword : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 40;
			Item.height = 40;
			Item.damage = 55;
			Item.DamageType = DamageClass.Melee;
			Item.knockBack = 6f;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.autoReuse = true;
			Item.useTurn = true;

			Item.shoot = ModContent.ProjectileType<SoulswordProjectile>();
			Item.shootSpeed = 11f;

			Item.value = Item.sellPrice(gold: 25);
			Item.rare = ItemRarityID.LightRed;
			Item.UseSound = SoundID.Item1;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.HellstoneBar, 12)
				.AddIngredient(ModContent.ItemType<AlmaDelInfierno>(), 5)
				.AddIngredient(ItemID.SoulofNight, 5)
				.AddTile(TileID.Hellforge)
				.Register();
		}
	}
}
