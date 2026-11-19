using System.Runtime.CompilerServices;
using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using System.Collections.Generic;
#pragma warning disable CS8618
namespace Fantasy
{
   public static class NetworkProtocolHelper
   {
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_Login> C2G_Login(this Session session, C2G_Login C2G_Login_request)
		{
			return (G2C_Login)await session.Call(C2G_Login_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_Login> C2G_Login(this Session session, string account, bool isTestLogin)
		{
			using var C2G_Login_request = Fantasy.C2G_Login.Create();
			C2G_Login_request.Account = account;
			C2G_Login_request.IsTestLogin = isTestLogin;
			return (G2C_Login)await session.Call(C2G_Login_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_Register> C2G_Register(this Session session, C2G_Register C2G_Register_request)
		{
			return (G2C_Register)await session.Call(C2G_Register_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_Register> C2G_Register(this Session session, string account)
		{
			using var C2G_Register_request = Fantasy.C2G_Register.Create();
			C2G_Register_request.Account = account;
			return (G2C_Register)await session.Call(C2G_Register_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_GetPlayer> C2G_GetPlayer(this Session session, C2G_GetPlayer C2G_GetPlayer_request)
		{
			return (G2C_GetPlayer)await session.Call(C2G_GetPlayer_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_GetPlayer> C2G_GetPlayer(this Session session)
		{
			using var C2G_GetPlayer_request = Fantasy.C2G_GetPlayer.Create();
			return (G2C_GetPlayer)await session.Call(C2G_GetPlayer_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_UpdateNickname> C2G_UpdateNickname(this Session session, C2G_UpdateNickname C2G_UpdateNickname_request)
		{
			return (G2C_UpdateNickname)await session.Call(C2G_UpdateNickname_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_UpdateNickname> C2G_UpdateNickname(this Session session, string nickname)
		{
			using var C2G_UpdateNickname_request = Fantasy.C2G_UpdateNickname.Create();
			C2G_UpdateNickname_request.Nickname = nickname;
			return (G2C_UpdateNickname)await session.Call(C2G_UpdateNickname_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void G2C_PlayerSync(this Session session, G2C_PlayerSync G2C_PlayerSync_message)
		{
			session.Send(G2C_PlayerSync_message);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void G2C_PlayerSync(this Session session, PlayerProfile player)
		{
			using var G2C_PlayerSync_message = Fantasy.G2C_PlayerSync.Create();
			G2C_PlayerSync_message.Player = player;
			session.Send(G2C_PlayerSync_message);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_SetAppearance> C2G_SetAppearance(this Session session, C2G_SetAppearance C2G_SetAppearance_request)
		{
			return (G2C_SetAppearance)await session.Call(C2G_SetAppearance_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_SetAppearance> C2G_SetAppearance(this Session session, int itemType, int appearanceId)
		{
			using var C2G_SetAppearance_request = Fantasy.C2G_SetAppearance.Create();
			C2G_SetAppearance_request.ItemType = itemType;
			C2G_SetAppearance_request.AppearanceId = appearanceId;
			return (G2C_SetAppearance)await session.Call(C2G_SetAppearance_request);
		}

   }
}