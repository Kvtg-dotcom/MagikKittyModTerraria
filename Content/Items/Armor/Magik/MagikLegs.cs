using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MagikKittyMod.Content.Items.Armor.Magik
{
	// Pieza de piernas del set de vanidad de Magik (Illyana Rasputin).
	[AutoloadEquip(EquipType.Legs)]
	public class MagikLegs : ModItem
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
				.AddIngredient(ItemID.Silk, 25)
				.AddTile(TileID.Loom)
				.Register();
		}
	}
}
