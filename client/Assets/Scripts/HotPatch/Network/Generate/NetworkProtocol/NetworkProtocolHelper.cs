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
		public static async FTask<G2C_Login> C2G_Login(this Session session, string account, string password, bool isTestLogin)
		{
			using var C2G_Login_request = Fantasy.C2G_Login.Create();
			C2G_Login_request.Account = account;
			C2G_Login_request.Password = password;
			C2G_Login_request.IsTestLogin = isTestLogin;
			return (G2C_Login)await session.Call(C2G_Login_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_Register> C2G_Register(this Session session, C2G_Register C2G_Register_request)
		{
			return (G2C_Register)await session.Call(C2G_Register_request);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static async FTask<G2C_Register> C2G_Register(this Session session, string account, string password)
		{
			using var C2G_Register_request = Fantasy.C2G_Register.Create();
			C2G_Register_request.Account = account;
			C2G_Register_request.Password = password;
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

   }
}