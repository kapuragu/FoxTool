using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace FoxTool.Fox.Types
{
    public interface IFoxValue : IXmlSerializable
    {
        void Read(Stream input, bool isBigEndian);
        void Write(Stream output, bool isBigEndian);
        int Size();
        void ResolveStringLiterals(FoxLookupTable lookupTable);
        void CalculateHashes();
        void CollectStringLookupLiterals(List<FoxStringLookupLiteral> literals);
    }
}
