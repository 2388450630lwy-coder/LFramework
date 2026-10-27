using LightProto;
using System;
using MemoryPack;
using System.Collections.Generic;
using Fantasy;
using Fantasy.Pool;
using Fantasy.Network.Interface;
using Fantasy.Serialize;

#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
#pragma warning disable CS8618
#pragma warning disable CS8601 // Possible null reference assignment in generated message copies.
// ReSharper disable InconsistentNaming
// ReSharper disable CollectionNeverUpdated.Global
// ReSharper disable RedundantTypeArgumentsOfMethod
// ReSharper disable PartialTypeWithSinglePart
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable PreferConcreteValueOverDefault
// ReSharper disable RedundantNameQualifier
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable CheckNamespace
// ReSharper disable FieldCanBeMadeReadOnly.Global
// ReSharper disable RedundantUsingDirective
// ReSharper disable ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
namespace Fantasy
{
    [Serializable]
    [ProtoContract]
    public partial class C2G_Login : AMessage, IRequest
    {
        public static C2G_Login Create(bool autoReturn = true)
        {
            var c2G_Login = MessageObjectPool<C2G_Login>.Rent();
            c2G_Login.AutoReturn = autoReturn;
            
            if (!autoReturn)
            {
                c2G_Login.SetIsPool(false);
            }
            
            return c2G_Login;
        }
        
        public void Return()
        {
            if (!AutoReturn)
            {
                SetIsPool(true);
                AutoReturn = true;
            }
            else if (!IsPool())
            {
                return;
            }
            Dispose();
        }

        public void Dispose()
        {
            if (!IsPool()) return; 
            Account = default;
            Password = default;
            MessageObjectPool<C2G_Login>.Return(this);
        }

        public void CopyTo(ref C2G_Login other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.Account = Account;
            other.Password = Password;

        }

        public C2G_Login DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.C2G_Login; } 
        [ProtoIgnore]
        public G2C_Login ResponseType { get; set; }
        [ProtoMember(1)]
        public string Account { get; set; }
        [ProtoMember(2)]
        public string Password { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class G2C_Login : AMessage, IResponse
    {
        public static G2C_Login Create(bool autoReturn = true)
        {
            var g2C_Login = MessageObjectPool<G2C_Login>.Rent();
            g2C_Login.AutoReturn = autoReturn;
            
            if (!autoReturn)
            {
                g2C_Login.SetIsPool(false);
            }
            
            return g2C_Login;
        }
        
        public void Return()
        {
            if (!AutoReturn)
            {
                SetIsPool(true);
                AutoReturn = true;
            }
            else if (!IsPool())
            {
                return;
            }
            Dispose();
        }

        public void Dispose()
        {
            if (!IsPool()) return; 
            ErrorCode = 0;
            Token = default;
            MessageObjectPool<G2C_Login>.Return(this);
        }

        public void CopyTo(ref G2C_Login other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.ErrorCode = ErrorCode;
            other.Token = Token;

        }

        public G2C_Login DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.G2C_Login; } 
        [ProtoMember(2)]
        public uint ErrorCode { get; set; }
        [ProtoMember(1)]
        public string Token { get; set; }
    }
}