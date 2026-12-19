using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Content.Projectiles;

namespace MagikKittyMod.Content.Items.Weapons
{
	public class ShadowcatFang : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 40;
			Item.height = 40;
			Item.damage = 48;
			Item.DamageType = DamageClass.Melee;
			Item.knockBack = 5f;
			Item.useTime = 15;
			Item.useAnimation = 15;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.autoReuse = true;
			Item.useTurn = true;

			Item.shoot = ModContent.ProjectileType<ShadowcatFangProjectile>();
			Item.shootSpeed = 13f;

			Item.value = Item.sellPrice(gold: 8);
			Item.rare = ItemRarityID.Yellow;
			Item.UseSound = SoundID.Item1;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.SoulofLight, 6)
				.AddIngredient(ItemID.CobaltBar, 12)
				.AddTile(TileID.Anvils)
				.Register();
		}
	}
}