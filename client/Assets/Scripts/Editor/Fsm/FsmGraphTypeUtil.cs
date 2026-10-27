using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Core;

namespace Game.Editor
{
    internal static class FsmGraphTypeUtil
    {
        private static List<Type> _cachedStateTypes;
        private static List<Type> _cachedOwnerTypes;

        public static IReadOnlyList<Type> GetFsmStateTypes()
        {
            if (_cachedStateTypes != null)
                return _cachedStateTypes;

            _cachedStateTypes = new List<Type>();
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type[] types;
                try
                {
                    types = assemblies[i].GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types;
                }

                if (types == null)
                    continue;

                for (int t = 0; t < types.Length; t++)
                {
                    Type type = types[t];
                    if (type == null || type.IsAbstract || type.IsGenericTypeDefinition)
                        continue;

                    if (!IsFsmStateType(type))
                        continue;

                    _cachedStateTypes.Add(type);
                }
            }

            _cachedStateTypes.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            return _cachedStateTypes;
        }

        public static IReadOnlyList<Type> GetOwnerCandidateTypes()
        {
            if (_cachedOwnerTypes != null)
                return _cachedOwnerTypes;

            var set = new HashSet<Type>();
            IReadOnlyList<Type> stateTypes = GetFsmStateTypes();
            for (int i = 0; i < stateTypes.Count; i++)
            {
                Type ownerType = GetFsmOwnerType(stateTypes[i]);
                if (ownerType != null)
                    set.Add(ownerType);
            }

            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type[] types;
                try
                {
                    types = assemblies[i].GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types;
                }

                if (types == null)
                    continue;

                for (int t = 0; t < types.Length; t++)
                {
                    Type type = types[t];
                    if (!IsOwnerCandidate(type))
                        continue;

                    set.Add(type);
                }
            }

            _cachedOwnerTypes = new List<Type>(set);
            _cachedOwnerTypes.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            return _cachedOwnerTypes;
        }

        private static Type GetFsmOwnerType(Type stateType)
        {
            Type cursor = stateType;
            while (cursor != null && cursor != typeof(object))
            {
                if (cursor.IsGenericType && cursor.GetGenericTypeDefinition() == typeof(FsmState<>))
                {
                    Type[] args = cursor.GetGenericArguments();
                    if (args.Length == 1)
                        return args[0];
                }

                cursor = cursor.BaseType;
            }

            return null;
        }

        private static bool IsOwnerCandidate(Type type)
        {
            if (type == null || !type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
                return false;

            if (type.IsNotPublic || type.IsNested)
                return false;

            if (string.IsNullOrEmpty(type.Namespace) || !type.Namespace.StartsWith("Game", StringComparison.Ordinal))
                return false;

            if (typeof(Attribute).IsAssignableFrom(type))
                return false;

            if (IsFsmStateType(type))
                return false;

            return true;
        }

        private static bool IsFsmStateType(Type type)
        {
            Type cursor = type;
            while (cursor != null && cursor != typeof(object))
            {
                if (cursor.IsGenericType && cursor.GetGenericTypeDefinition() == typeof(FsmState<>))
                    return true;

                cursor = cursor.BaseType;
            }

            return false;
        }

        public static bool IsCompositeStateType(Type type)
        {
            Type cursor = type;
            while (cursor != null && cursor != typeof(object))
            {
                if (cursor.IsGenericType && cursor.GetGenericTypeDefinition() == typeof(CompositeFsmState<>))
                    return true;

                cursor = cursor.BaseType;
            }

            return false;
        }

        public static string GetAssemblyQualifiedName(Type type)
        {
            if (type == null)
                return string.Empty;

            return type.AssemblyQualifiedName;
        }

        public static string GetDisplayName(string assemblyQualifiedName)
        {
            if (string.IsNullOrEmpty(assemblyQualifiedName))
                return "（通用组合）";

            Type type = Type.GetType(assemblyQualifiedName);
            return type != null ? type.Name : assemblyQualifiedName;
        }

        public static string GetOwnerDisplayName(string assemblyQualifiedName)
        {
            if (string.IsNullOrEmpty(assemblyQualifiedName))
                return "未设置";

            Type type = Type.GetType(assemblyQualifiedName);
            if (type != null)
                return type.FullName;

            return assemblyQualifiedName;
        }

        public static void InvalidateCache()
        {
            _cachedStateTypes = null;
            _cachedOwnerTypes = null;
        }

        public static string ShortId(string id)
        {
            if (string.IsNullOrEmpty(id))
                return "-";

            return id.Length <= 8 ? id : id.Substring(0, 8);
        }
    }
}
