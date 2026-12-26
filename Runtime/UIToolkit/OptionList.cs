using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Plain C# typed option list for ViewModels driving <see cref="SpinnerElement"/> (or <see cref="UnityEngine.UIElements.DropdownField"/>).
    /// Maps typed domain values (enums, ints, floats, presets) to display labels and option indices without assuming
    /// list position equals enum integer value, supporting nearest-match lookup for numeric grids.
    /// </summary>
    public sealed class OptionList<T>
    {
        public readonly struct Entry
        {
            public readonly T Value;
            public readonly string Label;

            public Entry(T value, string label)
            {
                Value = value;
                Label = label ?? string.Empty;
            }
        }

        private readonly Entry[] entries;
        private readonly string[] labels;

        public int Count => entries.Length;
        public IReadOnlyList<string> Labels => labels;
        public IReadOnlyList<Entry> Entries => entries;

        public OptionList(IReadOnlyList<Entry> items)
        {
            if (items == null || items.Count == 0)
            {
                entries = Array.Empty<Entry>();
                labels = Array.Empty<string>();
                return;
            }

            entries = new Entry[items.Count];
            labels = new string[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                entries[i] = items[i];
                labels[i] = items[i].Label;
            }
        }

        public static OptionList<T> FromValues(IReadOnlyList<T> values, Func<T, string> labelSelector)
        {
            if (values == null || values.Count == 0)
                return new OptionList<T>(Array.Empty<Entry>());

            var items = new Entry[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                T value = values[i];
                string label = labelSelector != null ? labelSelector(value) : value?.ToString() ?? string.Empty;
                items[i] = new Entry(value, label);
            }

            return new OptionList<T>(items);
        }

        public static OptionList<int> NumericRange(int min, int max, int step, string format = "{0}")
        {
            int low = Mathf.Min(min, max);
            int high = Mathf.Max(min, max);
            int safeStep = Mathf.Max(1, step);

            var items = new List<OptionList<int>.Entry>();
            for (int v = low; v <= high; v += safeStep)
                items.Add(new OptionList<int>.Entry(v, FormatSafe(format, v)));

            return new OptionList<int>(items);
        }

        public static OptionList<float> NumericRange(float min, float max, float step, string format = "{0:0%}")
        {
            float low = Mathf.Min(min, max);
            float high = Mathf.Max(min, max);
            float safeStep = Mathf.Max(0.0001f, step);

            var items = new List<OptionList<float>.Entry>();
            int steps = Mathf.FloorToInt((high - low) / safeStep + 0.0001f);
            for (int i = 0; i <= steps; i++)
            {
                float v = Mathf.Min(high, low + i * safeStep);
                items.Add(new OptionList<float>.Entry(v, FormatSafe(format, v)));
            }

            return new OptionList<float>(items);
        }

        public bool TryGetValue(int index, out T value)
        {
            if (index >= 0 && index < entries.Length)
            {
                value = entries[index].Value;
                return true;
            }

            value = default;
            return false;
        }

        public int IndexOf(T target, bool allowNearest = false)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (EqualityComparer<T>.Default.Equals(entries[i].Value, target))
                    return i;
            }

            if (!allowNearest || target is not IComparable comparable)
                return -1;

            int closestIndex = -1;
            double closestDiff = double.MaxValue;
            for (int i = 0; i < entries.Length; i++)
            {
                T candidate = entries[i].Value;
                if (candidate == null)
                    continue;

                try
                {
                    double diff = Math.Abs(Convert.ToDouble(comparable) - Convert.ToDouble(candidate));
                    if (diff >= closestDiff)
                        continue;

                    closestDiff = diff;
                    closestIndex = i;
                }
                catch (InvalidCastException)
                {
                    return -1;
                }
                catch (FormatException)
                {
                    return -1;
                }
            }

            return closestIndex;
        }

        internal static string FormatSafe<TVal>(string format, TVal value)
        {
            if (string.IsNullOrEmpty(format))
                return value?.ToString() ?? string.Empty;

            try
            {
                return string.Format(format, value);
            }
            catch (FormatException)
            {
                Debug.LogError($"{nameof(OptionList<T>)} expected a valid format string; actual: '{format}'.");
                return value?.ToString() ?? string.Empty;
            }
        }
    }
}
