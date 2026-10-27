using System;
using System.Globalization;
using System.Reflection;
using Game.Logger;

namespace Game.Core
{
    public static class FsmGraphCondition
    {
        public static readonly FsmGraphConditionOp[] AllOps =
        {
            FsmGraphConditionOp.IsTrue,
            FsmGraphConditionOp.IsFalse,
            FsmGraphConditionOp.Equal,
            FsmGraphConditionOp.NotEqual,
            FsmGraphConditionOp.Greater,
            FsmGraphConditionOp.GreaterOrEqual,
            FsmGraphConditionOp.Less,
            FsmGraphConditionOp.LessOrEqual
        };

        public static Func<IFsm<TOwner>, bool> Build<TOwner>(FsmGraphConditionKind kind, string key)
            where TOwner : class
        {
            return Build<TOwner>( kind, key, FsmGraphOwnerFieldKind.Bool, FsmGraphConditionOp.IsTrue, null);
        }

        public static Func<IFsm<TOwner>, bool> Build<TOwner>( FsmGraphConditionKind kind, string key,
            FsmGraphOwnerFieldKind valueKind,
            FsmGraphConditionOp op,
            string compareValue)
            where TOwner : class
        {
            if (kind == FsmGraphConditionKind.None)
                return _ => true;

            if (string.IsNullOrEmpty(key))
            {
                GameLogger.LogError("FsmGraphCondition key is empty.");
                return _ => false;
            }

            if (!IsOpAllowed(valueKind, op))
            {
                GameLogger.LogError($"FsmGraphCondition unsupported op={op} for {valueKind}.");
                return _ => false;
            }

            if (NeedsCompareValue(op) && !TryParseCompareValue(valueKind, compareValue, out _))
            {
                GameLogger.LogError($"FsmGraphCondition compare value invalid. Kind={valueKind}, Value={compareValue}");
                return _ => false;
            }

            string capturedKey = key;
            string capturedCompare = compareValue ?? string.Empty;
            if (kind == FsmGraphConditionKind.BlackboardBool)
            {
                return fsm => EvaluateBlackboard(fsm, capturedKey, valueKind, op, capturedCompare);
            }

            if (kind == FsmGraphConditionKind.OwnerBool)
            {
                return fsm => EvaluateOwner(fsm, capturedKey, valueKind, op, capturedCompare);
            }

            GameLogger.LogError($"FsmGraphCondition unsupported kind={kind}");
            return _ => false;
        }

        public static bool NeedsCompareValue(FsmGraphConditionOp op)
        {
            return op != FsmGraphConditionOp.IsTrue && op != FsmGraphConditionOp.IsFalse;
        }

        public static bool IsOpAllowed(FsmGraphOwnerFieldKind valueKind, FsmGraphConditionOp op)
        {
            if (valueKind == FsmGraphOwnerFieldKind.Bool)
                return op == FsmGraphConditionOp.IsTrue || op == FsmGraphConditionOp.IsFalse;

            if (valueKind == FsmGraphOwnerFieldKind.String)
                return op == FsmGraphConditionOp.Equal || op == FsmGraphConditionOp.NotEqual;

            return op == FsmGraphConditionOp.Equal ||
                op == FsmGraphConditionOp.NotEqual ||
                op == FsmGraphConditionOp.Greater ||
                op == FsmGraphConditionOp.GreaterOrEqual ||
                op == FsmGraphConditionOp.Less ||
                op == FsmGraphConditionOp.LessOrEqual;
        }

        public static FsmGraphConditionOp GetDefaultOp(FsmGraphOwnerFieldKind valueKind)
        {
            return valueKind == FsmGraphOwnerFieldKind.Bool
                ? FsmGraphConditionOp.IsTrue
                : FsmGraphConditionOp.Equal;
        }

        public static void EnsureCompatibleOp(FsmGraphEdgeData edge)
        {
            if (edge == null)
                return;

            if (IsOpAllowed(edge.ConditionValueKind, edge.ConditionOp))
                return;

            edge.ConditionOp = GetDefaultOp(edge.ConditionValueKind);
            if (!NeedsCompareValue(edge.ConditionOp))
                edge.ConditionCompareValue = string.Empty;
        }

        public static string GetSourceLabel(FsmGraphConditionKind kind)
        {
            switch (kind)
            {
                case FsmGraphConditionKind.BlackboardBool:
                    return "黑板";
                case FsmGraphConditionKind.OwnerBool:
                    return "Owner";
                default:
                    return "无条件";
            }
        }

        public static FsmGraphConditionKind ParseSourceLabel(string label)
        {
            if (label == GetSourceLabel(FsmGraphConditionKind.BlackboardBool))
                return FsmGraphConditionKind.BlackboardBool;

            if (label == GetSourceLabel(FsmGraphConditionKind.OwnerBool))
                return FsmGraphConditionKind.OwnerBool;

            return FsmGraphConditionKind.None;
        }

        public static string GetOpLabel(FsmGraphConditionOp op)
        {
            if (op == FsmGraphConditionOp.IsTrue)
                return "为 true";

            if (op == FsmGraphConditionOp.IsFalse)
                return "为 false";

            return GetOpSymbol(op);
        }

        public static FsmGraphConditionOp ParseOpLabel(string label)
        {
            for (int i = 0; i < AllOps.Length; i++)
            {
                FsmGraphConditionOp op = AllOps[i];
                if (label == GetOpLabel(op))
                    return op;
            }

            return FsmGraphConditionOp.IsTrue;
        }

        public static bool TryParseCompareValue(FsmGraphOwnerFieldKind valueKind, string raw, out object value)
        {
            value = null;
            string text = raw ?? string.Empty;
            switch (valueKind)
            {
                case FsmGraphOwnerFieldKind.Bool:
                    value = false;
                    return true;
                case FsmGraphOwnerFieldKind.Int:
                    if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
                        return false;
                    value = intValue;
                    return true;
                case FsmGraphOwnerFieldKind.Float:
                    if (!float.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands,
                        CultureInfo.InvariantCulture, out float floatValue))
                        return false;
                    value = floatValue;
                    return true;
                case FsmGraphOwnerFieldKind.String:
                    value = text;
                    return true;
                default:
                    return false;
            }
        }

        public static string GetOpSymbol(FsmGraphConditionOp op)
        {
            switch (op)
            {
                case FsmGraphConditionOp.IsTrue:
                    return string.Empty;
                case FsmGraphConditionOp.IsFalse:
                    return "为 false";
                case FsmGraphConditionOp.Equal:
                    return "==";
                case FsmGraphConditionOp.NotEqual:
                    return "!=";
                case FsmGraphConditionOp.Greater:
                    return ">";
                case FsmGraphConditionOp.GreaterOrEqual:
                    return ">=";
                case FsmGraphConditionOp.Less:
                    return "<";
                case FsmGraphConditionOp.LessOrEqual:
                    return "<=";
                default:
                    return op.ToString();
            }
        }

        private static bool EvaluateBlackboard<TOwner>( IFsm<TOwner> fsm, string key, FsmGraphOwnerFieldKind valueKind,
            FsmGraphConditionOp op,
            string compareValue)
            where TOwner : class
        {
            return fsm != null &&
                TryGetBlackboardValue(fsm, key, valueKind, out object actual) &&
                CompareValue(actual, valueKind, op, compareValue);
        }

        private static bool EvaluateOwner<TOwner>( IFsm<TOwner> fsm, string memberName,
            FsmGraphOwnerFieldKind valueKind, FsmGraphConditionOp op,
            string compareValue)
            where TOwner : class
        {
            return TryGetOwnerValue(fsm, memberName, valueKind, out object actual) &&
                CompareValue(actual, valueKind, op, compareValue);
        }

        private static bool TryGetBlackboardValue<TOwner>( IFsm<TOwner> fsm, string key,
            FsmGraphOwnerFieldKind valueKind, out object actual)
            where TOwner : class
        {
            actual = null;
            switch (valueKind)
            {
                case FsmGraphOwnerFieldKind.Bool:
                    if (!fsm.TryGetData(key, out bool boolValue))
                        return false;
                    actual = boolValue;
                    return true;
                case FsmGraphOwnerFieldKind.Int:
                    if (!fsm.TryGetData(key, out int intValue))
                        return false;
                    actual = intValue;
                    return true;
                case FsmGraphOwnerFieldKind.Float:
                    if (!fsm.TryGetData(key, out float floatValue))
                        return false;
                    actual = floatValue;
                    return true;
                case FsmGraphOwnerFieldKind.String:
                    if (!fsm.TryGetData(key, out string stringValue))
                        return false;
                    actual = stringValue;
                    return true;
                default:
                    return false;
            }
        }

        private static bool CompareValue( object actual, FsmGraphOwnerFieldKind valueKind, FsmGraphConditionOp op,
            string compareValue)
        {
            switch (valueKind)
            {
                case FsmGraphOwnerFieldKind.Bool:
                    return CompareBool(actual is bool flag && flag, op);
                case FsmGraphOwnerFieldKind.Int:
                    return actual is int intValue &&
                        CompareNumber(intValue, op, compareValue, FsmGraphOwnerFieldKind.Int);
                case FsmGraphOwnerFieldKind.Float:
                    return actual is float floatValue &&
                        CompareNumber(floatValue, op, compareValue, FsmGraphOwnerFieldKind.Float);
                case FsmGraphOwnerFieldKind.String:
                    return CompareString(actual as string ?? actual?.ToString(), op, compareValue);
                default:
                    return false;
            }
        }

        private static bool TryGetOwnerValue<TOwner>( IFsm<TOwner> fsm, string memberName,
            FsmGraphOwnerFieldKind valueKind, out object value)
            where TOwner : class
        {
            value = null;
            if (fsm?.Owner == null)
                return false;

            Type ownerType = fsm.Owner.GetType();
            Type expectedType = GetClrType(valueKind);
            PropertyInfo property = ownerType.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public);
            if (property != null && property.CanRead && property.PropertyType == expectedType)
            {
                try
                {
                    value = property.GetValue(fsm.Owner);
                    return true;
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"FsmGraphCondition Owner property failed. Owner={ownerType.Name}, Member={memberName}, Error={error}");
                    return false;
                }
            }

            FieldInfo field = ownerType.GetField(memberName, BindingFlags.Instance | BindingFlags.Public);
            if (field != null && field.FieldType == expectedType)
            {
                try
                {
                    value = field.GetValue(fsm.Owner);
                    return true;
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"FsmGraphCondition Owner field failed. Owner={ownerType.Name}, Member={memberName}, Error={error}");
                    return false;
                }
            }

            GameLogger.LogError($"FsmGraphCondition Owner member not found. Owner={ownerType.Name}, Member={memberName}, Kind={valueKind}");
            return false;
        }

        private static bool CompareBool(bool actual, FsmGraphConditionOp op)
        {
            if (op == FsmGraphConditionOp.IsTrue)
                return actual;

            if (op == FsmGraphConditionOp.IsFalse)
                return !actual;

            return false;
        }

        private static bool CompareNumber<T>( T actual, FsmGraphConditionOp op, string compareValue,
            FsmGraphOwnerFieldKind valueKind)
            where T : IComparable<T>
        {
            if (!NeedsCompareValue(op))
                return false;

            if (!TryParseCompareValue(valueKind, compareValue, out object parsed) || parsed is not T expected)
                return false;

            return CompareOrdered(actual.CompareTo(expected), op);
        }

        private static bool CompareString(string actual, FsmGraphConditionOp op, string compareValue)
        {
            string left = actual ?? string.Empty;
            string right = compareValue ?? string.Empty;
            int order = string.CompareOrdinal(left, right);
            if (op == FsmGraphConditionOp.Equal)
                return order == 0;

            if (op == FsmGraphConditionOp.NotEqual)
                return order != 0;

            return false;
        }

        private static bool CompareOrdered(int compareResult, FsmGraphConditionOp op)
        {
            switch (op)
            {
                case FsmGraphConditionOp.Equal:
                    return compareResult == 0;
                case FsmGraphConditionOp.NotEqual:
                    return compareResult != 0;
                case FsmGraphConditionOp.Greater:
                    return compareResult > 0;
                case FsmGraphConditionOp.GreaterOrEqual:
                    return compareResult >= 0;
                case FsmGraphConditionOp.Less:
                    return compareResult < 0;
                case FsmGraphConditionOp.LessOrEqual:
                    return compareResult <= 0;
                default:
                    return false;
            }
        }

        private static Type GetClrType(FsmGraphOwnerFieldKind valueKind)
        {
            switch (valueKind)
            {
                case FsmGraphOwnerFieldKind.Int:
                    return typeof(int);
                case FsmGraphOwnerFieldKind.Float:
                    return typeof(float);
                case FsmGraphOwnerFieldKind.String:
                    return typeof(string);
                default:
                    return typeof(bool);
            }
        }
    }
}
