using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Avisa no Console quando um campo [SerializeField] de referência ficou vazio.</summary>
    public static class InspectorCheck
    {
        public static List<string> Missing(MonoBehaviour target)
        {
            var missing = new List<string>();
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
            {
                if (!field.IsDefined(typeof(SerializeField))) continue;
                object value = field.GetValue(target);
                if (value is Object[] items)
                {
                    for (int i = 0; i < items.Length; i++)
                        if (items[i] == null) missing.Add($"{field.Name}[{i}]");
                }
                // "Equals(null)" pega também a referência vazia que a Unity guarda como objeto falso.
                else if (typeof(Object).IsAssignableFrom(field.FieldType) && (value == null || value.Equals(null)))
                    missing.Add(field.Name);
            }
            return missing;
        }

        /// <summary>Para o OnValidate. O clique na mensagem seleciona o objeto.</summary>
        public static void Warn(MonoBehaviour target)
        {
            foreach (string field in Missing(target))
                Debug.LogWarning($"{target.name}: preencha \"{field}\" em {target.GetType().Name}.", target);
        }
    }
}
