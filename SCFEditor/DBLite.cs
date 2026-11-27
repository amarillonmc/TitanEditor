using System;
using System.Data;
using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace TitanEditor
{
    public class DBLite
    {
        public static DBLite dbMu;
        public static DBLite dbMe;
        public static DBLite mdb;

        public const int PasswordIterations = 600000;
        public Exception ExError { get; private set; }

        private readonly string catalogPath;
        private readonly string catalogPassword;
        private readonly OdbcConnection connection = new OdbcConnection();
        private OdbcTransaction transaction;
        private OdbcCommand readCommand;
        private OdbcDataReader reader;

        public DBLite() { }

        public DBLite(string path, string password)
        {
            catalogPath = path;
            catalogPassword = password;
        }

        public bool Connect()
        {
            OdbcConnectionStringBuilder options = new OdbcConnectionStringBuilder();
            options.Driver = "Microsoft Access Driver (*.mdb)";
            options["DBQ"] = catalogPath;
            options["ReadOnly"] = "1";
            if (!String.IsNullOrEmpty(catalogPassword))
                options["PWD"] = catalogPassword;
            return TestConnection(options);
        }

        public bool ConnectMySql(string driver, string host, int port, string database, string user, string password)
        {
            if (port < 1 || port > 65535)
                throw new ArgumentOutOfRangeException("port");
            OdbcConnectionStringBuilder options = new OdbcConnectionStringBuilder();
            options.Driver = driver;
            options["SERVER"] = host;
            options["PORT"] = port;
            options["DATABASE"] = database;
            options["UID"] = user;
            options["PWD"] = password;
            options["CHARSET"] = "utf8mb4";
            options["FOUND_ROWS"] = "1";
            return TestConnection(options);
        }

        private bool TestConnection(OdbcConnectionStringBuilder options)
        {
            try
            {
                Close();
                connection.ConnectionString = options.ConnectionString;
                connection.Open();
                ExError = null;
                return true;
            }
            catch (OdbcException error)
            {
                ExError = error;
                return false;
            }
            finally
            {
                connection.Close();
            }
        }

        private void Open()
        {
            if (connection.State == ConnectionState.Closed)
                connection.Open();
        }

        public void Close()
        {
            try
            {
                if (reader != null)
                    reader.Dispose();
            }
            finally
            {
                reader = null;
                if (readCommand != null)
                {
                    readCommand.Dispose();
                    readCommand = null;
                }
                if (transaction == null)
                    connection.Close();
            }
        }

        private OdbcCommand CreateCommand(string sql, object[] values)
        {
            OdbcCommand command = connection.CreateCommand();
            try
            {
                command.CommandText = sql;
                command.Transaction = transaction;
                foreach (object value in values)
                {
                    OdbcParameter parameter = new OdbcParameter();
                    if (value is byte[])
                    {
                        byte[] bytes = (byte[])value;
                        parameter.OdbcType = OdbcType.VarBinary;
                        parameter.Size = Math.Max(bytes.Length, 1);
                    }
                    else if (value is string)
                    {
                        parameter.OdbcType = OdbcType.NVarChar;
                        parameter.Size = Math.Max(((string)value).Length, 1);
                    }
                    parameter.Value = value ?? DBNull.Value;
                    command.Parameters.Add(parameter);
                }
                return command;
            }
            catch
            {
                command.Dispose();
                throw;
            }
        }

        public bool Read(string sql, params object[] values)
        {
            Close();
            try
            {
                Open();
                readCommand = CreateCommand(sql, values);
                reader = readCommand.ExecuteReader();
                return true;
            }
            catch
            {
                Close();
                throw;
            }
        }

        public bool Fetch()
        {
            return reader.Read();
        }

        public int ExecuteRequired(string sql, params object[] values)
        {
            Close();
            try
            {
                Open();
                using (OdbcCommand command = CreateCommand(sql, values))
                    return command.ExecuteNonQuery();
            }
            finally
            {
                Close();
            }
        }

        public bool Exec(string sql, params object[] values)
        {
            ExecuteRequired(sql, values);
            return true;
        }

        public void ExecuteTransaction(Action<DBLite> work)
        {
            if (transaction != null)
                throw new InvalidOperationException("A database transaction is already open.");
            Close();
            try
            {
                Open();
                transaction = connection.BeginTransaction();
                work(this);
                Close();
                transaction.Commit();
            }
            catch
            {
                try
                {
                    Close();
                }
                finally
                {
                    if (transaction != null)
                        transaction.Rollback();
                }
                throw;
            }
            finally
            {
                if (transaction != null)
                {
                    transaction.Dispose();
                    transaction = null;
                }
                Close();
            }
        }

        private object Value(string column)
        {
            return String.IsNullOrEmpty(column) ? reader.GetValue(0) : reader[column];
        }

        public string GetAsString(string column)
        {
            return Convert.ToString(Value(column), CultureInfo.CurrentCulture);
        }

        public int GetAsInteger(string column)
        {
            object value = Value(column);
            return value == DBNull.Value ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        public long GetAsInteger64(string column)
        {
            object value = Value(column);
            return value == DBNull.Value ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        public float GetAsFloat(string column)
        {
            object value = Value(column);
            return value == DBNull.Value ? 0 : Convert.ToSingle(value, CultureInfo.InvariantCulture);
        }

        public byte[] GetAsBinary(string column)
        {
            object value = Value(column);
            return value == DBNull.Value ? null : (byte[])value;
        }

        public static byte[] CreatePasswordHash(string password, out byte[] salt)
        {
            if (String.IsNullOrEmpty(password) || password.Length > 10)
                throw new ArgumentException("The game password must contain 1 to 10 printable ASCII characters.");
            foreach (char character in password)
                if (character < '!' || character > '~')
                    throw new ArgumentException("The game password accepts printable ASCII without spaces.");

            salt = new byte[16];
            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
                random.GetBytes(salt);
            byte[] input = Encoding.ASCII.GetBytes(password);
            try
            {
                using (Rfc2898DeriveBytes derivation = new Rfc2898DeriveBytes(input, salt, PasswordIterations, HashAlgorithmName.SHA256))
                    return derivation.GetBytes(32);
            }
            finally
            {
                Array.Clear(input, 0, input.Length);
            }
        }

        public static string CreatePersonalId()
        {
            char[] digits = new char[13];
            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
            {
                byte[] buffer = new byte[32];
                int count = 0;
                while (count < digits.Length)
                {
                    random.GetBytes(buffer);
                    foreach (byte value in buffer)
                    {
                        if (value >= 250)
                            continue;
                        digits[count++] = (char)('0' + value % 10);
                        if (count == digits.Length)
                            break;
                    }
                }
            }
            return new String(digits);
        }
    }
}
