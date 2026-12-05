namespace BaseLibrary;

/// <summary>
/// Abre um arquivo so para leitura convivendo com quem o tem aberto para escrita (outro programa com a planilha
/// aberta, um editor). <c>File.OpenRead</c> usa <see cref="FileShare.Read"/>, que o Windows recusa quando outro
/// processo ja escreve no arquivo, ainda que esse processo aceite leitores. Trava exclusiva
/// (<see cref="FileShare.None"/>) continua lancando <see cref="IOException"/>: quem chama depende de ver o erro.
/// </summary>
internal static class SharedReadStream
{
    public static FileStream Open(string path)
        => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
}
