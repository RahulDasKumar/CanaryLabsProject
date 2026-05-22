using CsvHelper;
using CsvHelper.Configuration.Attributes;
using System.Globalization;
using MySql.Data.MySqlClient;

namespace file;
class Machine
{
    [Name("machineID")] public int MachineId { get; set; }
    [Name("model")] public string Model { get; set; } = string.Empty;
    [Name("age")] public int Age { get; set; }
}

class Failure
{
    [Name("datetime")] public DateTime Timestamp { get; set; }
    [Name("machineID")] public int MachineId { get; set; }
    [Name("failure")] public string FailureType { get; set; } = string.Empty;
}

class Maintenance
{
    [Name("datetime")] public DateTime Timestamp { get; set; }
    [Name("machineID")] public int MachineId { get; set; }
    [Name("comp")] public string Component { get; set; } = string.Empty;
}

class Error
{
    [Name("datetime")] public DateTime Timestamp { get; set; }
    [Name("machineID")] public int MachineId { get; set; }
    [Name("errorID")] public string ErrorId { get; set; } = string.Empty;
}


class CsvLoader
{
    public List<T> Load<T>(string filepath)
    {
        using var reader = new StreamReader(filepath);
        using var csv = new CsvReader(reader, CultureInfo.CurrentCulture);
        return csv.GetRecords<T>().ToList();
    }
}


class DbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public MySqlConnection Create()
    {
        var con = new MySqlConnection(_connectionString);
        con.Open();
        return con;
    }
}


interface IRepository<T>
{
    void InsertMany(IEnumerable<T> records);
}

class MachineRepository : IRepository<Machine>
{
    private readonly MySqlConnection _con;

    public MachineRepository(MySqlConnection con) => _con = con;

    public void CreateTable()
    {
        Execute(@"CREATE TABLE IF NOT EXISTS machineinfo (
            machineID INT PRIMARY KEY,
            model VARCHAR(255),
            age INT
        );");
    }

    public void InsertMany(IEnumerable<Machine> records)
    {
        foreach (var m in records)
            Execute($"INSERT IGNORE INTO machineinfo (machineID, model, age) VALUES ({m.MachineId}, '{m.Model}', {m.Age});");
    }

    private void Execute(string sql)
    {
        using var cmd = new MySqlCommand(sql, _con);
        cmd.ExecuteNonQuery();
    }
}

class FailureRepository : IRepository<Failure>
{
    private readonly MySqlConnection _con;

    public FailureRepository(MySqlConnection con) => _con = con;

    public void CreateTable()
    {
        Execute(@"CREATE TABLE IF NOT EXISTS failures (
            datetime DATETIME,
            machineID INT,
            failure VARCHAR(255),
            FOREIGN KEY (machineID) REFERENCES machineinfo(machineID)
        );");
    }

    public void InsertMany(IEnumerable<Failure> records)
    {
        foreach (var f in records)
            Execute($"INSERT INTO failures (datetime, machineID, failure) VALUES ('{f.Timestamp:yyyy-MM-dd HH:mm:ss}', {f.MachineId}, '{f.FailureType}');");
    }

    private void Execute(string sql)
    {
        using var cmd = new MySqlCommand(sql, _con);
        cmd.ExecuteNonQuery();
    }
}

class MaintenanceRepository : IRepository<Maintenance>
{
    private readonly MySqlConnection _con;

    public MaintenanceRepository(MySqlConnection con) => _con = con;

    public void CreateTable()
    {
        Execute(@"CREATE TABLE IF NOT EXISTS maintenence (
            datetime DATETIME,
            machineID INT,
            comp VARCHAR(255),
            FOREIGN KEY (machineID) REFERENCES machineinfo(machineID)
        );");
    }

    public void InsertMany(IEnumerable<Maintenance> records)
    {
        foreach (var m in records)
            Execute($"INSERT INTO maintenence (datetime, machineID, comp) VALUES ('{m.Timestamp:yyyy-MM-dd HH:mm:ss}', {m.MachineId}, '{m.Component}');");
    }

    private void Execute(string sql)
    {
        using var cmd = new MySqlCommand(sql, _con);
        cmd.ExecuteNonQuery();
    }
}

class ErrorRepository : IRepository<Error>
{
    private readonly MySqlConnection _con;

    public ErrorRepository(MySqlConnection con) => _con = con;

    public void CreateTable()
    {
        Execute(@"CREATE TABLE IF NOT EXISTS errors (
            datetime DATETIME,
            machineID INT,
            errorID VARCHAR(255),
            FOREIGN KEY (machineID) REFERENCES machineinfo(machineID)
        );");
    }

    public void InsertMany(IEnumerable<Error> records)
    {
        foreach (var e in records)
            Execute($"INSERT INTO errors (datetime, machineID, errorID) VALUES ('{e.Timestamp:yyyy-MM-dd HH:mm:ss}', {e.MachineId}, '{e.ErrorId}');");
    }

    private void Execute(string sql)
    {
        using var cmd = new MySqlCommand(sql, _con);
        cmd.ExecuteNonQuery();
    }
}

class Loader
{
    public void createAndPopulateTables()
    {
        var loader = new CsvLoader();

        var machines = loader.Load<Machine>("Data/PdM_machines.csv");
        var failures = loader.Load<Failure>("Data/PdM_failures.csv");
        var maintenance = loader.Load<Maintenance>("Data/PdM_maint.csv");
        var errors = loader.Load<Error>("Data/PdM_errors.csv");

        string connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
            ?? "server=localhost;userid=root;password=Redbud11!;database=machineinformation";

        var factory = new DbConnectionFactory(connectionString);
        using var con = factory.Create();

        var machineRepo = new MachineRepository(con);
        var failureRepo = new FailureRepository(con);
        var maintenanceRepo = new MaintenanceRepository(con);
        var errorRepo = new ErrorRepository(con);

        machineRepo.CreateTable();
        maintenanceRepo.CreateTable();
        errorRepo.CreateTable();
        failureRepo.CreateTable();

        machineRepo.InsertMany(machines);
        failureRepo.InsertMany(failures);
        maintenanceRepo.InsertMany(maintenance);
        errorRepo.InsertMany(errors);


        Console.WriteLine("Done.");
    }
    
}

