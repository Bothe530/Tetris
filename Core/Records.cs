using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace Tetris.Core;

public sealed class Records(string path)
{
    private readonly object gate = new();
    private long best;
    public (long Score, string Message) Update(long score)
    {
        lock (gate)
        {
            best = Math.Max(best, score);
            string? temp = null;
            try
            {
                string message = "";
                long stored;
                try
                {
                    using var reader = XmlReader.Create(path, new XmlReaderSettings { MaxCharactersInDocument = 4096 });
                    var root = XElement.Load(reader);
                    if (root.Name != "HighScore" || !long.TryParse(root.Value, NumberStyles.None,
                        CultureInfo.InvariantCulture, out stored)) throw new FormatException();
                }
                catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
                { stored = 0; }
                catch (Exception e) when (e is XmlException or FormatException)
                { stored = 0; message = "纪录文件损坏，已使用本次会话纪录。"; }
                best = Math.Max(best, stored);
                if (best > stored)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
                    temp = path + "." + Guid.NewGuid() + ".tmp";
                    new XElement("HighScore", best).Save(temp);
                    File.Move(temp, path, true);
                    temp = null;
                }
                return (best, message);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { return (best, "暂时无法读写纪录，游戏可继续。"); }
            finally
            {
                if (temp != null)
                {
                    try { File.Delete(temp); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }
}
