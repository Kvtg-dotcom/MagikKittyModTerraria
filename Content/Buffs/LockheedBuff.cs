using Terraria;
using Terraria.ModLoader;
using MagikKittyMod.Content.Items.Pets;
using MagikKittyMod.Content.Projectiles;

namespace MagikKittyMod.Content.Buffs
{
	// Buff que mantiene activa a la mascota Lockheed mientras esté "invocado".
	public class LockheedBuff : ModBuff
	{
		// Si el objeto de Lockheed estaba en la ranura de mascota en el tick anterior.
		private bool petItemWasEquipped;

		public override void SetStaticDefaults()
		{
			Main.buffNoTimeDisplay[Type] = true;
			Main.vanityPet[Type] = true;
		}

		public override void Update(Player player, ref int buffIndex)
		{
			bool unused = false;
    		player.BuffHandle_SpawnPetIfNeededAndSetTime(buffIndex, ref unused, ModContent.ProjectileType<LockheedPet>());
		}
	}
}