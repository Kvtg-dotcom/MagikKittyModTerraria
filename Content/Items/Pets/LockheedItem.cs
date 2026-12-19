using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Content.Projectiles;
using MagikKittyMod.Content.Buffs;

namespace MagikKittyMod.Content.Items.Pets
{
	// Objeto que invoca a Lockheed, el pequeño dragón púrpura de Kitty Pryde,
	// como mascota. No se fabrica: aparece en cofres de la mazmorra con un
	// 10% de probabilidad (ver Common/Systems/DungeonLootSystem.cs).
	public class LockheedItem : ModItem
	{
		public override void SetDefaults()
		{
			// Partimos de los valores de un objeto de mascota vainilla y los
			// ajustamos: tamaño, animación de uso, sonido, etc.
			Item.CloneDefaults(ItemID.ZephyrFish);
			Item.width = 24;
			Item.height = 24;
			Item.shoot = ModContent.ProjectileType<LockheedPet>();
			Item.buffType = ModContent.BuffType<LockheedBuff>();
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 3);
		}

		public override bool CanUseItem(Player player)
		{
			return player.ownedProjectileCounts[Item.shoot] < 1;
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer)
			{
				player.AddBuff(Item.buffType, 3600);
			}

			return true;
		}

		// No tiene receta: se obtiene únicamente en cofres de la mazmorra.
	}
}
