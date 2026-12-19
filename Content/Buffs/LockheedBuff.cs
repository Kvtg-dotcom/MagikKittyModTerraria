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
			// Mientras el jugador tenga el buff, este se renueva solo (dura "para siempre").
			player.buffTime[buffIndex] = 18000;

			if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[ModContent.ProjectileType<LockheedPet>()] == 0)
			{
				Terraria.Projectile.NewProjectile(player.GetSource_Buff(buffIndex), player.Center, Microsoft.Xna.Framework.Vector2.Zero, ModContent.ProjectileType<LockheedPet>(), 0, 0f, player.whoAmI);
			}

			CheckPetSlot(player);
		}

		// Si quitas a Lockheed de la ranura de mascota (o la ocultas), se quita tambien su buff
		// y con el desaparece la mascota.
		private void CheckPetSlot(Player player)
		{
			if (player.whoAmI != Main.myPlayer)
				return;

			bool equipped = player.miscEquips[0].type == ModContent.ItemType<LockheedItem>() && !player.hideMisc[0];

			if (petItemWasEquipped && !equipped)
			{
				int buffIndex = player.FindBuffIndex(ModContent.BuffType<LockheedBuff>());
				if (buffIndex >= 0)
					player.DelBuff(buffIndex);
			}

			petItemWasEquipped = equipped;
		}
	}
}