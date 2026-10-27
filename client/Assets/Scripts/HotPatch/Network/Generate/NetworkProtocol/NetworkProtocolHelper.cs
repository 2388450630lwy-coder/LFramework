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
		public static async FTask<G2C_Login> C2G_Login(this Session session, string account, string password)
		{
			using var C2G_Login_request = Fantasy.C2G_Login.Create();
			C2G_Login_request.Account = account;
			C2G_Login_request.Password = password;
			return (G2C_Login)await session.Call(C2G_Login_request);
		}

   }
}