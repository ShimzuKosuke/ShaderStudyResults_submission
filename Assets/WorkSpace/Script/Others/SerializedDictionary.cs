using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// シリアライズ可能なDictionary(通常のDictionaryはInspectorに表示されない)。
/// 参考 : https://qiita.com/kat_out/items/98420ae6dcdfee58dd07
/// </summary>
/// <typeparam name="K">Keyの型</typeparam>
/// <typeparam name="V">Valueの型</typeparam>
[System.Serializable]
public class SerializedDictionary<K, V> : Dictionary<K, V>, ISerializationCallbackReceiver
{
    [System.Serializable]
    internal class KeyValue // internal : 同じアセンブリ内でのみアクセス可能
    {
        public K Key;
        public V Value;

        public KeyValue(K key, V value)
        {
            Key = key;
            Value = value;
        }
    }
    [SerializeField] List<KeyValue> m_list; // シリアライズ用のリスト

    public virtual K DefaultKey => default;

    void ISerializationCallbackReceiver.OnAfterDeserialize()
    {
        Clear();
        if (m_list == null) return;

        foreach (var item in m_list)
        {
            K key = item.Key;

            bool isEmpty = key == null || key.Equals(DefaultKey);
            
            // keyがnullでない場合のみ ContainsKey をチェックする
            bool isDuplicate = !isEmpty && ContainsKey(key);

            if (isEmpty || isDuplicate)
            {
                K defaultKey = DefaultKey;
                if (defaultKey != null && ContainsKey(defaultKey))
                {
                    Debug.LogWarning($"[SerializedDictionary] Keyが未設定または重複している要素があります。");
                }
                key = defaultKey;
            }

            // keyが最終的にnullでないことを保証して代入
            if (key != null)
            {
                this[key] = item.Value;
            }
        }    
    }


    void ISerializationCallbackReceiver.OnBeforeSerialize()
    {
        m_list = new List<KeyValue>(Count);
        foreach (var kvp in this)
        {
            m_list.Add(new KeyValue(kvp.Key, kvp.Value));
        }
    }
}
[System.Serializable]
public class SerializedDictionary<V> : SerializedDictionary<string, V>
{
    public override string DefaultKey => string.Empty;
}
[System.Serializable]
public class SerializedDictionaryC<K, V> : SerializedDictionary<K, V> where K : new()
{
    public override K DefaultKey => new();
}
