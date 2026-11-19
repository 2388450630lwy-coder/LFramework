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
            IsTestLogin = default;
            MessageObjectPool<C2G_Login>.Return(this);
        }

        public void CopyTo(ref C2G_Login other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.Account = Account;
            other.IsTestLogin = IsTestLogin;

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
        [ProtoMember(3)]
        public bool IsTestLogin { get; set; }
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
            if (Player != null)
            {
                Player.Dispose();
                Player = null;
            }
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
            other.Player = Player?.DeepCopy();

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
        [ProtoMember(3)]
        public PlayerProfile Player { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class C2G_Register : AMessage, IRequest
    {
        public static C2G_Register Create(bool autoReturn = true)
        {
            var c2G_Register = MessageObjectPool<C2G_Register>.Rent();
            c2G_Register.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                c2G_Register.SetIsPool(false);
            }

            return c2G_Register;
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
            MessageObjectPool<C2G_Register>.Return(this);
        }

        public void CopyTo(ref C2G_Register other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.Account = Account;

        }

        public C2G_Register DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.C2G_Register; }
        [ProtoIgnore]
        public G2C_Register ResponseType { get; set; }
        [ProtoMember(1)]
        public string Account { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class G2C_Register : AMessage, IResponse
    {
        public static G2C_Register Create(bool autoReturn = true)
        {
            var g2C_Register = MessageObjectPool<G2C_Register>.Rent();
            g2C_Register.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                g2C_Register.SetIsPool(false);
            }

            return g2C_Register;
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
            PlayerId = default;
            MessageObjectPool<G2C_Register>.Return(this);
        }

        public void CopyTo(ref G2C_Register other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.ErrorCode = ErrorCode;
            other.PlayerId = PlayerId;

        }

        public G2C_Register DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.G2C_Register; }
        [ProtoMember(2)]
        public uint ErrorCode { get; set; }
        [ProtoMember(1)]
        public long PlayerId { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class PlayerProfile : AMessage, IDisposable
    {
        public static PlayerProfile Create(bool autoReturn = true)
        {
            var playerProfile = MessageObjectPool<PlayerProfile>.Rent();
            playerProfile.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                playerProfile.SetIsPool(false);
            }

            return playerProfile;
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
            PlayerId = default;
            Nickname = default;
            Level = default;
            Experience = default;
            AvatarId = default;
            AvatarFrameId = default;
            foreach (var __t in Items) __t.Dispose();
            Items.Clear();
            ServerTimeUtc = default;
            MessageObjectPool<PlayerProfile>.Return(this);
        }

        public void CopyTo(ref PlayerProfile other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.PlayerId = PlayerId;
            other.Nickname = Nickname;
            other.Level = Level;
            other.Experience = Experience;
            other.AvatarId = AvatarId;
            other.AvatarFrameId = AvatarFrameId;
            other.Items = new List<PlayerItem>(Items.Count);
            foreach (var __item in Items) other.Items.Add(__item.DeepCopy());
            other.ServerTimeUtc = ServerTimeUtc;

        }

        public PlayerProfile DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        [ProtoMember(1)]
        public long PlayerId { get; set; }
        [ProtoMember(2)]
        public string Nickname { get; set; }
        [ProtoMember(3)]
        public int Level { get; set; }
        [ProtoMember(4)]
        public long Experience { get; set; }
        [ProtoMember(5)]
        public int AvatarId { get; set; }
        [ProtoMember(6)]
        public int AvatarFrameId { get; set; }
        [ProtoMember(7)]
        public List<PlayerItem> Items { get; set; } = new List<PlayerItem>();
        [ProtoMember(8)]
        public long ServerTimeUtc { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class PlayerItem : AMessage, IDisposable
    {
        public static PlayerItem Create(bool autoReturn = true)
        {
            var playerItem = MessageObjectPool<PlayerItem>.Rent();
            playerItem.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                playerItem.SetIsPool(false);
            }

            return playerItem;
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
            ItemId = default;
            Count = default;
            ExpiresAtUtc = default;
            IsAppearanceUnlockPending = default;
            AppearanceTicketCount = default;
            MessageObjectPool<PlayerItem>.Return(this);
        }

        public void CopyTo(ref PlayerItem other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.ItemId = ItemId;
            other.Count = Count;
            other.ExpiresAtUtc = ExpiresAtUtc;
            other.IsAppearanceUnlockPending = IsAppearanceUnlockPending;
            other.AppearanceTicketCount = AppearanceTicketCount;

        }

        public PlayerItem DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        [ProtoMember(1)]
        public int ItemId { get; set; }
        [ProtoMember(2)]
        public long Count { get; set; }
        [ProtoMember(3)]
        public long ExpiresAtUtc { get; set; }
        [ProtoMember(4)]
        public bool IsAppearanceUnlockPending { get; set; }
        [ProtoMember(5)]
        public long AppearanceTicketCount { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class C2G_GetPlayer : AMessage, IRequest
    {
        public static C2G_GetPlayer Create(bool autoReturn = true)
        {
            var c2G_GetPlayer = MessageObjectPool<C2G_GetPlayer>.Rent();
            c2G_GetPlayer.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                c2G_GetPlayer.SetIsPool(false);
            }

            return c2G_GetPlayer;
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
            MessageObjectPool<C2G_GetPlayer>.Return(this);
        }

        public void CopyTo(ref C2G_GetPlayer other)
        {
            if (other == null)
            {
                other = Create(false);
            }

        }

        public C2G_GetPlayer DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.C2G_GetPlayer; }
        [ProtoIgnore]
        public G2C_GetPlayer ResponseType { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class G2C_GetPlayer : AMessage, IResponse
    {
        public static G2C_GetPlayer Create(bool autoReturn = true)
        {
            var g2C_GetPlayer = MessageObjectPool<G2C_GetPlayer>.Rent();
            g2C_GetPlayer.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                g2C_GetPlayer.SetIsPool(false);
            }

            return g2C_GetPlayer;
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
            if (Player != null)
            {
                Player.Dispose();
                Player = null;
            }
            MessageObjectPool<G2C_GetPlayer>.Return(this);
        }

        public void CopyTo(ref G2C_GetPlayer other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.ErrorCode = ErrorCode;
            other.Player = Player?.DeepCopy();

        }

        public G2C_GetPlayer DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.G2C_GetPlayer; }
        [ProtoMember(2)]
        public uint ErrorCode { get; set; }
        [ProtoMember(1)]
        public PlayerProfile Player { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class C2G_UpdateNickname : AMessage, IRequest
    {
        public static C2G_UpdateNickname Create(bool autoReturn = true)
        {
            var c2G_UpdateNickname = MessageObjectPool<C2G_UpdateNickname>.Rent();
            c2G_UpdateNickname.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                c2G_UpdateNickname.SetIsPool(false);
            }

            return c2G_UpdateNickname;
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
            Nickname = default;
            MessageObjectPool<C2G_UpdateNickname>.Return(this);
        }

        public void CopyTo(ref C2G_UpdateNickname other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.Nickname = Nickname;

        }

        public C2G_UpdateNickname DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.C2G_UpdateNickname; }
        [ProtoIgnore]
        public G2C_UpdateNickname ResponseType { get; set; }
        [ProtoMember(1)]
        public string Nickname { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class G2C_UpdateNickname : AMessage, IResponse
    {
        public static G2C_UpdateNickname Create(bool autoReturn = true)
        {
            var g2C_UpdateNickname = MessageObjectPool<G2C_UpdateNickname>.Rent();
            g2C_UpdateNickname.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                g2C_UpdateNickname.SetIsPool(false);
            }

            return g2C_UpdateNickname;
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
            if (Player != null)
            {
                Player.Dispose();
                Player = null;
            }
            MessageObjectPool<G2C_UpdateNickname>.Return(this);
        }

        public void CopyTo(ref G2C_UpdateNickname other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.ErrorCode = ErrorCode;
            other.Player = Player?.DeepCopy();

        }

        public G2C_UpdateNickname DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.G2C_UpdateNickname; }
        [ProtoMember(2)]
        public uint ErrorCode { get; set; }
        [ProtoMember(1)]
        public PlayerProfile Player { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class G2C_PlayerSync : AMessage, IMessage
    {
        public static G2C_PlayerSync Create(bool autoReturn = true)
        {
            var g2C_PlayerSync = MessageObjectPool<G2C_PlayerSync>.Rent();
            g2C_PlayerSync.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                g2C_PlayerSync.SetIsPool(false);
            }

            return g2C_PlayerSync;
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
            if (Player != null)
            {
                Player.Dispose();
                Player = null;
            }
            MessageObjectPool<G2C_PlayerSync>.Return(this);
        }

        public void CopyTo(ref G2C_PlayerSync other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.Player = Player?.DeepCopy();

        }

        public G2C_PlayerSync DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.G2C_PlayerSync; }
        [ProtoMember(1)]
        public PlayerProfile Player { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class C2G_SetAppearance : AMessage, IRequest
    {
        public static C2G_SetAppearance Create(bool autoReturn = true)
        {
            var c2G_SetAppearance = MessageObjectPool<C2G_SetAppearance>.Rent();
            c2G_SetAppearance.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                c2G_SetAppearance.SetIsPool(false);
            }

            return c2G_SetAppearance;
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
            ItemType = default;
            AppearanceId = default;
            MessageObjectPool<C2G_SetAppearance>.Return(this);
        }

        public void CopyTo(ref C2G_SetAppearance other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.ItemType = ItemType;
            other.AppearanceId = AppearanceId;

        }

        public C2G_SetAppearance DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.C2G_SetAppearance; }
        [ProtoIgnore]
        public G2C_SetAppearance ResponseType { get; set; }
        [ProtoMember(1)]
        public int ItemType { get; set; }
        [ProtoMember(2)]
        public int AppearanceId { get; set; }
    }
    [Serializable]
    [ProtoContract]
    public partial class G2C_SetAppearance : AMessage, IResponse
    {
        public static G2C_SetAppearance Create(bool autoReturn = true)
        {
            var g2C_SetAppearance = MessageObjectPool<G2C_SetAppearance>.Rent();
            g2C_SetAppearance.AutoReturn = autoReturn;

            if (!autoReturn)
            {
                g2C_SetAppearance.SetIsPool(false);
            }

            return g2C_SetAppearance;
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
            if (Player != null)
            {
                Player.Dispose();
                Player = null;
            }
            MessageObjectPool<G2C_SetAppearance>.Return(this);
        }

        public void CopyTo(ref G2C_SetAppearance other)
        {
            if (other == null)
            {
                other = Create(false);
            }
            other.ErrorCode = ErrorCode;
            other.Player = Player?.DeepCopy();

        }

        public G2C_SetAppearance DeepCopy()
        {
            var other = Create(false);
            CopyTo(ref other);
            return other;
        }
        public uint OpCode() { return OuterOpcode.G2C_SetAppearance; }
        [ProtoMember(2)]
        public uint ErrorCode { get; set; }
        [ProtoMember(1)]
        public PlayerProfile Player { get; set; }
    }
}