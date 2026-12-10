using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.Interaction
{
    /// <summary>
    /// Một đoạn hội thoại: các câu nói lần lượt. Lưu thành asset (Assets/Data/HoiThoai) để sửa lời trong Inspector;
    /// dựng lại scene không làm mất. Tạo mới: chuột phải trong Project → Create → Phàm Nhân Vấn Đạo → Hội thoại.
    /// </summary>
    [CreateAssetMenu(fileName = "HoiThoai", menuName = "Phàm Nhân Vấn Đạo/Hội thoại")]
    public sealed class DialogueData : ScriptableObject
    {
        [Serializable]
        public struct Line
        {
            [Tooltip("Người nói. Để trống là NPC đang được hỏi chuyện.")]
            public string speaker;
            [TextArea(2, 5)] public string text;

            public Line(string speaker, string text)
            {
                this.speaker = speaker;
                this.text = text;
            }
        }

        [SerializeField] private Line[] lines = Array.Empty<Line>();

        public IReadOnlyList<Line> Lines => lines;
    }
}
