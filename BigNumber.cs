using System;
using System.Collections.Generic;
using System.Text;

namespace LabaPYAT
{
    public class BigNumber
    {
        private const int Base = 1000;
        private readonly List<int> number;

        public BigNumber() { number = new List<int> { 0 }; }

        public BigNumber(long value)
        {
            if (value < 0) throw new ArgumentException("Отрицательные значения не поддерживаем");
            number = new List<int>();
            if (value == 0) { number.Add(0); return; }
            while (value > 0) { number.Add((int)(value % Base)); value /= Base; }
        }

        private BigNumber(List<int> source) { number = new List<int>(source); Trim(); }

        private void Trim()
        {
            while (number.Count > 1 && number[number.Count - 1] == 0)
                number.RemoveAt(number.Count - 1);
        }

        public bool IsZero => number.Count == 1 && number[0] == 0;

        public BigNumber Clone() => new BigNumber(number);

        private BigNumber Add(BigNumber b)
        {
            var r = new List<int>();
            int carry = 0;
            int max = Math.Max(number.Count, b.number.Count);
            for (int i = 0; i < max; i++)
            {
                int s = carry;
                if (i < number.Count) s += number[i];
                if (i < b.number.Count) s += b.number[i];
                r.Add(s % Base); carry = s / Base;
            }
            if (carry > 0) r.Add(carry);
            return new BigNumber(r);
        }

        private BigNumber Subtract(BigNumber b)
        {
            var r = new List<int>();
            int borrow = 0;
            for (int i = 0; i < number.Count; i++)
            {
                int d = number[i] - borrow;
                if (i < b.number.Count) d -= b.number[i];
                if (d < 0) { d += Base; borrow = 1; } else borrow = 0;
                r.Add(d);
            }
            return new BigNumber(r);
        }

        private BigNumber Multiply(BigNumber b)
        {
            if (IsZero || b.IsZero) return new BigNumber();
            var r = new List<int>();
            for (int i = 0; i < number.Count + b.number.Count; i++) r.Add(0);
            for (int i = 0; i < number.Count; i++)
            {
                long carry = 0;
                for (int j = 0; j < b.number.Count; j++)
                {
                    long cur = r[i + j] + (long)number[i] * b.number[j] + carry;
                    r[i + j] = (int)(cur % Base); carry = cur / Base;
                }
                int k = i + b.number.Count;
                while (carry > 0)
                {
                    long cur = r[k] + carry;
                    r[k] = (int)(cur % Base); carry = cur / Base; k++;
                }
            }
            return new BigNumber(r);
        }

        private BigNumber Divide(long d)
        {
            if (d <= 0) throw new DivideByZeroException();
            var r = new List<int>();
            for (int i = 0; i < number.Count; i++) r.Add(0);
            long rem = 0;
            for (int i = number.Count - 1; i >= 0; i--)
            {
                long cur = rem * Base + number[i];
                r[i] = (int)(cur / d); rem = cur % d;
            }
            return new BigNumber(r);
        }

        public BigNumber AddValue(BigNumber o) => Add(o);
        public BigNumber SubtractValue(BigNumber o) => CompareTo(o) < 0 ? new BigNumber() : Subtract(o);
        public BigNumber MultiplyValue(BigNumber o) => Multiply(o);
        public BigNumber DivideValue(long d) => Divide(d);
        public BigNumber MultiplyValue(long f) => Multiply(new BigNumber(f));

        public static BigNumber operator +(BigNumber a, BigNumber b) => a.Add(b);
        public static BigNumber operator -(BigNumber a, BigNumber b) => a.SubtractValue(b);
        public static BigNumber operator *(BigNumber a, BigNumber b) => a.Multiply(b);
        public static BigNumber operator /(BigNumber a, long d) => a.Divide(d);
        public static BigNumber operator *(BigNumber a, long f) => a.Multiply(new BigNumber(f));

        public int CompareTo(BigNumber other)
        {
            if (number.Count != other.number.Count)
                return number.Count > other.number.Count ? 1 : -1;
            for (int i = number.Count - 1; i >= 0; i--)
                if (number[i] != other.number[i])
                    return number[i] > other.number[i] ? 1 : -1;
            return 0;
        }

        public static bool operator >(BigNumber a, BigNumber b) => a.CompareTo(b) > 0;
        public static bool operator <(BigNumber a, BigNumber b) => a.CompareTo(b) < 0;
        public static bool operator >=(BigNumber a, BigNumber b) => a.CompareTo(b) >= 0;
        public static bool operator <=(BigNumber a, BigNumber b) => a.CompareTo(b) <= 0;

        public override string ToString()
        {
            var sb = new StringBuilder();
            for (int i = number.Count - 1; i >= 0; i--)
            {
                if (i == number.Count - 1) sb.Append(number[i].ToString());
                else sb.Append(number[i].ToString("D3"));
            }
            return sb.ToString();
        }

        public static BigNumber Parse(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return new BigNumber(0);
            if (s.StartsWith("-")) return new BigNumber(0);
            int pad = (3 - s.Length % 3) % 3;
            s = new string('0', pad) + s;
            var result = new BigNumber(0);
            for (int i = 0; i < s.Length; i += 3)
            {
                int block = int.Parse(s.Substring(i, 3));
                result = result.MultiplyValue(1000).AddValue(new BigNumber(block));
            }
            return result;
        }
    }
}