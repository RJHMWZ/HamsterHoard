using UnityEditor;
using UnityEngine;

namespace HamsterHoard
{
    [CustomEditor(typeof(HoardLevel))]
    public sealed class HoardLevelEditor : Editor
    {
        static readonly string[] Grades = { "Lv.1", "Lv.2", "Lv.3" };
        static readonly string[] Neighbors = { "小鼠", "松鼠", "乌龟", "浣熊" };
        static readonly (string Field, string Label) Damage = (nameof(DeviceStats.Damage), "单次伤害");
        static readonly (string Field, string Label) Interval = (nameof(DeviceStats.Interval), "攻击间隔／秒");
        static readonly (string Field, string Label) ShotSpeed = (nameof(DeviceStats.ShotSpeed), "弹速／格每秒");

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.LabelField("武器数值", EditorStyles.boldLabel);
            SerializedProperty devices = serializedObject.FindProperty(nameof(HoardLevel.Devices));
            if (devices.arraySize == 4)
            {
                Device(devices, Snack.Seed, "瓜子 · 同列直射",
                    Damage, Interval, (nameof(DeviceStats.Range), "前方射程／格"), ShotSpeed);
                Device(devices, Snack.Cookie, "曲奇 · 横向投掷和溅射",
                    Damage, Interval, (nameof(DeviceStats.Range), "横向射程／格"), ShotSpeed,
                    (nameof(DeviceStats.Splash), "溅射半径／格"), (nameof(DeviceStats.AimDepth), "索敌深度／格"));
                Device(devices, Snack.Jelly, "果冻 · 地板减速",
                    (nameof(DeviceStats.Slow), "减速比例"), (nameof(DeviceStats.AreaRadius), "范围半径／格"));
                Device(devices, Snack.Walnut, "核桃 · 可被啃碎的路障",
                    (nameof(DeviceStats.Durability), "路障耐久"));
            }
            else EditorGUILayout.PropertyField(devices, true);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("敌人数值", EditorStyles.boldLabel);
            Table(serializedObject.FindProperty(nameof(HoardLevel.Neighbors)), Neighbors,
                (nameof(EnemyStats.Health), "生命值"), (nameof(EnemyStats.Speed), "移速／格每秒"),
                (nameof(EnemyStats.Bite), "啃咬耐久／秒"), (nameof(EnemyStats.SlowResistance), "减速抗性"));
            EditorGUILayout.HelpBox("比例用小数填写，例如 0.35 = 35%。实际减速 = 果冻减速 ×（1 − 敌人抗性）。", MessageType.None);
            EditorGUILayout.Space();
            DrawPropertiesExcluding(serializedObject, "m_Script", nameof(HoardLevel.Devices), nameof(HoardLevel.Neighbors));
            serializedObject.ApplyModifiedProperties();
        }

        static void Device(SerializedProperty devices, Snack kind, string title, params (string Field, string Label)[] rows)
        {
            EditorGUILayout.LabelField(title, EditorStyles.miniBoldLabel);
            SerializedProperty levels = devices.GetArrayElementAtIndex((int)kind - 1).FindPropertyRelative(nameof(DeviceFamily.Levels));
            Table(levels, Grades, rows);
            EditorGUILayout.Space(4);
        }

        static void Table(SerializedProperty values, string[] headers, params (string Field, string Label)[] rows)
        {
            if (values.arraySize != headers.Length)
            {
                EditorGUILayout.PropertyField(values, true);
                return;
            }

            float labelWidth = Mathf.Clamp(EditorGUIUtility.currentViewWidth * .38f, 100, 150);
            float valueWidth = Mathf.Max(30, (EditorGUIUtility.currentViewWidth - labelWidth - 44) / headers.Length);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("数值", EditorStyles.miniBoldLabel, GUILayout.Width(labelWidth));
                    foreach (string header in headers)
                        GUILayout.Label(header, EditorStyles.miniBoldLabel, GUILayout.Width(valueWidth));
                }
                foreach (var row in rows)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(row.Label, GUILayout.Width(labelWidth));
                        for (int i = 0; i < headers.Length; i++)
                        {
                            SerializedProperty field = values.GetArrayElementAtIndex(i).FindPropertyRelative(row.Field);
                            EditorGUILayout.PropertyField(field, GUIContent.none, GUILayout.Width(valueWidth));
                        }
                    }
                }
            }
        }
    }
}
