using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MagikKittyMod.Content.Items.Armor.Kitty
{
	// Pieza de torso del set de vanidad de Kitty Pryde.
	[AutoloadEquip(EquipType.Body)]
	public class KittyBody : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 18;
			Item.height = 18;
			Item.value = Item.sellPrice(silver: 50);
			Item.rare = ItemRarityID.Blue;
			Item.vanity = true;
		}

				public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Silk, 27)
				.AddIngredient(ItemID.RedDye, 1)
				.AddTile(TileID.Loom)
				.Register();
		}
	}
}