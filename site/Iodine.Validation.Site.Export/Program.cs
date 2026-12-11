namespace Iodine.Validation.Site.Export;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: Iodine.Validation.Site.Export <repository root> <output folder>");
            return 2;
        }

        MarkdownExport export = MarkdownExport.Load(Path.GetFullPath(args[0]));
        IReadOnlyList<string> problems = export.WriteTo(Path.GetFullPath(args[1]));
        foreach (string problem in problems)
        {
            Console.Error.WriteLine(problem);
        }

        if (problems.Count > 0)
        {
            return 1;
        }

        Console.WriteLine($"Wrote {export.PageCount} Markdown pages, llms.txt and llms-full.txt to {args[1]}.");
        return 0;
    }
}
