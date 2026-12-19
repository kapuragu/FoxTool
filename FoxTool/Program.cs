using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FoxTool.Fox;

namespace FoxTool
{
    public static class Program
    {
        private static readonly Dictionary<ulong, string> GlobalHashNameDictionary = new Dictionary<ulong, string>();

        private static readonly List<string> DecompilableExtensions = new List<string>
        {
            ".bnd",
            ".clo",
            ".des",
            ".evf",
            ".fox2",
            ".fsd",
            ".lad",
            ".parts",
            ".ph",
            ".phsd",
            ".sdf",
            ".sim",
            ".tgt",
            ".vdp",
            ".veh",
            ".vfxlf"
        };
        public static bool isCompile;
        public static bool isDecompile;
        public static bool isBigEndian;
        private const string argCompile = "-c";
        private const string argDecompile = "-d";
        private const string argBigEndian = "-be";

        private static void Main(string[] args)
        {
            foreach (var arg in args)
            {
                var option = arg.ToLower();
                switch (option)
                {
                    case argCompile:
                        isCompile = true;
                        continue;
                    case argDecompile:
                        isDecompile = true;
                        continue;
                    case argBigEndian:
                        isBigEndian = true;
                        continue;
                    default:
                        string path = option;
                        if (File.Exists(path))
                        {
                            string fileExtension = Path.GetExtension(path);
                            // Also fagx, fdmg, fox
                            if (isCompile || fileExtension.Equals(".xml", StringComparison.OrdinalIgnoreCase))
                            {
                                CompileFile(path, isBigEndian);
                            }
                            else if (isDecompile || IsDecompilable(fileExtension))
                            {
                                DecompileFile(path, isBigEndian);
                            }
                            else
                            {
                                ShowNotDecompilableError();
                            }
                        }
                        else if (Directory.Exists(path))
                        {
                            DecompileFile(path, isBigEndian);
                        }
                        else
                        {
                            Console.WriteLine("Unknown option: {0}", option);
                        }
                        continue;
                }
            }
            
            if (args.Length==0)
                ShowUsageInfo();
        }

        private static void CompileFile(string path, bool isBE)
        {
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
            string outFileName = Path.Combine(Path.GetDirectoryName(path), fileNameWithoutExtension);
            using (FileStream input = new FileStream(path, FileMode.Open))
            using (FileStream output = new FileStream(outFileName, FileMode.Create))
            {
                try
                {
                    Console.WriteLine("Compiling {0}", path);
                    FoxConverter.CompileFox(input, output, isBE);
                }
                catch (Exception e)
                {
                    Console.WriteLine("Error compiling {0}: {1}", path, e);
                }
            }
        }

        private static void ShowUsageInfo()
        {
            Console.WriteLine("FoxTool by Atvaark\n" +
                              "  A tool for compiling and decompiling Fox Engine XML files.\n" +
                              "Information:\n" +
                              "  Compiled XML files have these file extensions:\n" +
                              "  BND CLO DES EVF FOX2 FSD LAD PARTS PH PHSD SDF SIM TGT VDP VEH VFXLF\n" +
                              "Usage:\n" +
                              "  FoxTool [-d|-c] file_path|folder_path\n" +
                              "Examples:\n" +
                              "  FoxTool file_path.xml      - Compile the XML file\n" +
                              "  FoxTool -c file_path       - Compile the XML file\n" +
                              "  FoxTool file_path          - Decompile the file to XML\n" +
                              "  FoxTool -d file_path       - Decompile the file to XML\n" +
                              "  FoxTool folder_path        - Decompile all suitable files in the folder to XML\n" +
                              "  FoxTool -d folder_path     - Decompile all suitable files in the folder to XML\n" +
                              "  FoxTool -be file_path.xml  - Compile the XML file into Big Endian\n" +
                              "  FoxTool -be file_path      - Decompile the Big Endian file to XML");
        }

        private static bool IsDecompilable(string fileExtension)
        {
            return DecompilableExtensions.Contains(fileExtension, StringComparer.OrdinalIgnoreCase);
        }

        private static void DecompileFile(string path, bool isBE)
        {
            try
            {
                Console.WriteLine("Reading dictionary");
                ReadGlobalHashNameDictionary();
            }
            catch (Exception e)
            {
                Console.WriteLine("Error while reading the dictionary: {0}", e);
                return;
            }

            if (File.Exists(path))
            {
                if (IsDecompilable(Path.GetExtension(path)) == false)
                {
                    ShowNotDecompilableError();
                    return;
                }

                var file = new FileInfo(path);
                Console.WriteLine("Decompiling {0}", file.FullName);
                try
                {
                    DecompileFile(file, isBE);
                }
                catch (Exception e)
                {
                    Console.WriteLine("Error decompiling {0}: {1}", path, e);
                }
            }
            else if (Directory.Exists(path))
            {
                foreach (var file in GetFileList(new DirectoryInfo(path), true, DecompilableExtensions))
                {
                    Console.WriteLine("Decompiling {0}", file.FullName);
                    try
                    {
                        DecompileFile(file, isBE);
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine("Error decompiling {0}: {1}", path, e);
                    }
                }
            }
            else
            {
                ShowUsageInfo();
            }
        }

        private static void ShowNotDecompilableError()
        {
            Console.WriteLine("The provided file is not decompilable.");
        }

        private static void DecompileFile(FileInfo file, bool isBE)
        {
            string fileName = string.Format("{0}.xml", Path.GetFileName(file.Name));
            string outputName = Path.Combine(file.DirectoryName, fileName);
            using (FileStream input = new FileStream(file.FullName, FileMode.Open))
            using (FileStream output = new FileStream(outputName, FileMode.Create))
            {
                try
                {
                    FoxLookupTable lookupTable = new FoxLookupTable(GlobalHashNameDictionary);
                    var foxFile = FoxFile.ReadFoxFile(input, lookupTable, isBE);
                    FoxConverter.DecompileFox(foxFile, output, isBE);
                }
                catch (Exception e)
                {
                    Console.WriteLine("Error decompiling {0}: {1}", file.FullName, e);
                }
            }
        }

        private static List<FileInfo> GetFileList(DirectoryInfo fileDirectory, bool recursively, List<string> extensions)
        {
            List<FileInfo> files = new List<FileInfo>();
            if (recursively)
            {
                foreach (var directory in fileDirectory.GetDirectories())
                {
                    files.AddRange(GetFileList(directory, recursively, extensions));
                }
            }
            files.AddRange(
                fileDirectory.GetFiles()
                    .Where(f => extensions.Contains(f.Extension, StringComparer.CurrentCultureIgnoreCase)));
            return files;
        }

        private static void ReadGlobalHashNameDictionary()
        {
            string executingAssemblyLocation = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string path = Path.Combine(executingAssemblyLocation, "fox_dictionary.txt");
            foreach (var line in File.ReadAllLines(path))
            {
                ulong hash = Hashing.HashString(line);
                if (GlobalHashNameDictionary.ContainsKey(hash) == false)
                {
                    GlobalHashNameDictionary.Add(hash, line);
                }
            }
        }
    }
}
