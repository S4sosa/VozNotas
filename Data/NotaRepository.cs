using SQLite;
using VozNotas.Models;

namespace VozNotas.Data;
public class NotaRepository
{
    private SQLiteAsyncConnection? _db;

    private async Task Init()
    {
        if (_db is not null) return;
        var ruta = Path.Combine(FileSystem.AppDataDirectory, "notas.db3");
        _db = new SQLiteAsyncConnection(ruta);
        await _db.CreateTableAsync<Nota>();
    }

    public async Task GuardarAsync(Nota n) { await Init(); await _db!.InsertAsync(n); }

    public async Task<List<Nota>> ListarAsync()
    {
        await Init();
        return await _db!.Table<Nota>().OrderByDescending(n => n.Id).ToListAsync();
    }

    public async Task EliminarAsync(Nota n) { await Init(); await _db!.DeleteAsync(n); }
}