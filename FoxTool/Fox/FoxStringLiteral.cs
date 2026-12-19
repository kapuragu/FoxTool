using System;
using System.IO;

namespace FoxTool.Fox
{
    public class FoxStringLiteral : FoxStringLiteralBase
    {
        public FoxStringLiteral()
        {
        }

        public FoxStringLiteral(string literal, FoxHash hash)
            : base(literal, hash)
        {
        }

        public override void Write(Stream output, bool isBigEndian)
        {
            Hash.Write(output,isBigEndian);
        }

        public static FoxStringLiteral ReadStringLiteral(Stream input, bool isBigEndian)
        {
            FoxStringLiteral foxStringLiteral = new FoxStringLiteral();
            foxStringLiteral.Read(input,isBigEndian);
            return foxStringLiteral;
        }

        private void Read(Stream input, bool isBigEndian)
        {
            Hash = FoxHash.ReadFoxHash(input,isBigEndian);
        }

        public static int Size()
        {
            return FoxHash.Size;
        }

        public override string ToString()
        {
            return Literal ?? String.Format("0x{0:X8}", Hash.HashValue);
        }
    }
}
