using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Xml;

namespace GenealogyApp.API
{
    /// <summary>
    /// Implementacja API do zarządzania drzewami genealogicznymi - dokumentacja metod w IGenealogyApi.cs
    /// </summary>
    public class GenealogyApi : IGenealogyApi
    {
        private readonly string _connectionString;

        public GenealogyApi(string connectionString)
        {
            _connectionString = connectionString;
        }


        public int CreateFamilyTree(string nazwa)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                // Tworzymy pusty dokument XML z korzeniem <Rodzina>
                string emptyXml = "<Rodzina></Rodzina>";

                // Dodajemy nowe drzewo do bazy
                using (SqlCommand cmd = new SqlCommand(
                    "INSERT INTO DrzewaRodzinne (Nazwa, StrukturaXML) VALUES (@Nazwa, @StrukturaXML); SELECT SCOPE_IDENTITY();",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@Nazwa", nazwa);
                    cmd.Parameters.AddWithValue("@StrukturaXML", emptyXml);

                    // Pobieramy ID utworzonego drzewa
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }


        public DataTable GetAllFamilyTrees()
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (SqlCommand cmd = new SqlCommand("SELECT DrzewoID, Nazwa FROM DrzewaRodzinne", connection))
                {
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        return dataTable;
                    }
                }
            }
        }

        public DataTable GetFamilyTreeById(int drzewoId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (SqlCommand cmd = new SqlCommand(
                    "SELECT DrzewoID, Nazwa, StrukturaXML FROM DrzewaRodzinne WHERE DrzewoID = @DrzewoID",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        return dataTable;
                    }
                }
            }
        }


        public bool AddPerson(int drzewoId, int osobaId, string imie, string nazwisko, string plec,
                              string ojciecId, string matkaId, string dataUrodzenia, string dataSmierci)
        {
            ojciecId = string.IsNullOrWhiteSpace(ojciecId) || ojciecId == "0" ? "null" : ojciecId;
            matkaId = string.IsNullOrWhiteSpace(matkaId) || matkaId == "0" ? "null" : matkaId;
            dataUrodzenia = string.IsNullOrWhiteSpace(dataUrodzenia) ? "null" : dataUrodzenia;
            dataSmierci = string.IsNullOrWhiteSpace(dataSmierci) ? "null" : dataSmierci;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Pobierz aktualny XML z bazy
                        string selectXml = "SELECT StrukturaXML FROM DrzewaRodzinne WHERE DrzewoID = @DrzewoID";
                        string xmlString;

                        using (SqlCommand cmd = new SqlCommand(selectXml, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                            var result = cmd.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                            {
                                transaction.Rollback();
                                return false;
                            }
                            xmlString = (string)result;
                        }

                        // 2. Załaduj XML do XmlDocument
                        var xmlDoc = new System.Xml.XmlDocument();
                        xmlDoc.LoadXml(xmlString);

                        // 3. Stwórz nowy węzeł Osoba
                        var osobaNode = xmlDoc.CreateElement("Osoba");

                        void AppendChildNode(string name, string value)
                        {
                            var node = xmlDoc.CreateElement(name);
                            node.InnerText = value;
                            osobaNode.AppendChild(node);
                        }

                        AppendChildNode("Osoba_id", osobaId.ToString());
                        AppendChildNode("Imie", imie);
                        AppendChildNode("Nazwisko", nazwisko);
                        AppendChildNode("Plec", plec);
                        AppendChildNode("Ojciec_id", ojciecId);
                        AppendChildNode("Matka_id", matkaId);
                        AppendChildNode("Urodziny", dataUrodzenia);
                        AppendChildNode("Smierc", dataSmierci);

                        // 4. Dodaj nową Osobę do Rodzina
                        var rodzinaNode = xmlDoc.SelectSingleNode("/Rodzina");
                        if (rodzinaNode == null)
                        {
                            transaction.Rollback();
                            return false; // Brak głównego węzła Rodzina
                        }
                        rodzinaNode.AppendChild(osobaNode);

                        // 5. Zapisz zmodyfikowany XML z powrotem do bazy
                        using (SqlCommand updateCmd = new SqlCommand("UPDATE DrzewaRodzinne SET StrukturaXML = @xml WHERE DrzewoID = @DrzewoID", connection, transaction))
                        {
                            updateCmd.Parameters.AddWithValue("@xml", xmlDoc.OuterXml);
                            updateCmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                            updateCmd.ExecuteNonQuery();
                        }

                        // 6. (opcjonalnie) Sprawdź, czy osoba została dodana
                        using (SqlCommand checkCmd = new SqlCommand(@"
                    SELECT COUNT(*)
                    FROM DrzewaRodzinne
                    CROSS APPLY StrukturaXML.nodes('/Rodzina/Osoba') AS T(Osoba)
                    WHERE DrzewoID = @DrzewoID AND T.Osoba.value('(Osoba_id)[1]', 'int') = @OsobaID", connection, transaction))
                        {
                            checkCmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                            checkCmd.Parameters.AddWithValue("@OsobaID", osobaId);
                            int count = (int)checkCmd.ExecuteScalar();
                            if (count == 0)
                            {
                                transaction.Rollback();
                                return false;
                            }
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        return false;
                    }
                }
            }
        }

        public bool UpdatePerson(int drzewoId, int osobaId, string imie, string nazwisko, string plec,
                         string ojciecId, string matkaId, string dataUrodzenia, string dataSmierci)
        {
            ojciecId = string.IsNullOrWhiteSpace(ojciecId) || ojciecId == "0" ? "null" : ojciecId;
            matkaId = string.IsNullOrWhiteSpace(matkaId) || matkaId == "0" ? "null" : matkaId;
            dataUrodzenia = string.IsNullOrWhiteSpace(dataUrodzenia) ? "null" : dataUrodzenia;
            dataSmierci = string.IsNullOrWhiteSpace(dataSmierci) ? "null" : dataSmierci;

            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    using (SqlTransaction transaction = connection.BeginTransaction())
                    {
                        // Pobierz XML
                        string selectXml = "SELECT StrukturaXML FROM DrzewaRodzinne WHERE DrzewoID = @DrzewoID";
                        string xmlString;

                        using (SqlCommand cmd = new SqlCommand(selectXml, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                            var result = cmd.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                            {
                                transaction.Rollback();
                                return false;
                            }
                            xmlString = (string)result;
                        }

                        // Załaduj XML
                        var xmlDoc = new System.Xml.XmlDocument();
                        xmlDoc.LoadXml(xmlString);

                        // Znajdź osobę (bez cudzysłowów dla liczby)
                        var osobaNode = xmlDoc.SelectSingleNode($"/Rodzina/Osoba[Osoba_id={osobaId}]");
                        if (osobaNode == null)
                        {
                            transaction.Rollback();
                            return false;
                        }

                        void UpdateNode(string nodeName, string value)
                        {
                            var node = osobaNode.SelectSingleNode(nodeName);
                            if (node != null)
                                node.InnerText = value;
                            else
                            {
                                var newNode = xmlDoc.CreateElement(nodeName);
                                newNode.InnerText = value;
                                osobaNode.AppendChild(newNode);
                            }
                        }

                        UpdateNode("Imie", imie);
                        UpdateNode("Nazwisko", nazwisko);
                        UpdateNode("Plec", plec);
                        UpdateNode("Ojciec_id", ojciecId);
                        UpdateNode("Matka_id", matkaId);
                        UpdateNode("Urodziny", dataUrodzenia);
                        UpdateNode("Smierc", dataSmierci);

                        // Aktualizuj XML w bazie
                        using (SqlCommand updateCmd = new SqlCommand("UPDATE DrzewaRodzinne SET StrukturaXML = @xml WHERE DrzewoID = @DrzewoID", connection, transaction))
                        {
                            updateCmd.Parameters.AddWithValue("@xml", xmlDoc.OuterXml);
                            updateCmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                            updateCmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                // Możesz tu dodać logowanie, np. do pliku lub debugera
                System.Diagnostics.Debug.WriteLine("UpdatePerson Exception: " + ex.Message);
                return false;
            }
        }

        public bool DeletePerson(int drzewoId, int osobaId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Pobierz XML z bazy
                        string selectXml = "SELECT StrukturaXML FROM DrzewaRodzinne WHERE DrzewoID = @DrzewoID";
                        string xmlString;

                        using (SqlCommand cmd = new SqlCommand(selectXml, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                            var result = cmd.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                            {
                                transaction.Rollback();
                                return false;
                            }
                            xmlString = (string)result;
                        }

                        // 2. Załaduj XML do XmlDocument
                        var xmlDoc = new System.Xml.XmlDocument();
                        xmlDoc.LoadXml(xmlString);

                        // 3. Zmień Ojciec_id na "null" dla dzieci osoby usuwanej
                        var nodesFather = xmlDoc.SelectNodes($"/Rodzina/Osoba[Ojciec_id='{osobaId}']");
                        if (nodesFather != null)
                        {
                            foreach (System.Xml.XmlNode node in nodesFather)
                            {
                                var ojciecIdNode = node.SelectSingleNode("Ojciec_id");
                                if (ojciecIdNode != null)
                                    ojciecIdNode.InnerText = "null";
                            }
                        }

                        // 4. Zmień Matka_id na "null" dla dzieci osoby usuwanej
                        var nodesMother = xmlDoc.SelectNodes($"/Rodzina/Osoba[Matka_id='{osobaId}']");
                        if (nodesMother != null)
                        {
                            foreach (System.Xml.XmlNode node in nodesMother)
                            {
                                var matkaIdNode = node.SelectSingleNode("Matka_id");
                                if (matkaIdNode != null)
                                    matkaIdNode.InnerText = "null";
                            }
                        }

                        // 5. Usuń osobę o podanym ID
                        var osobaNode = xmlDoc.SelectSingleNode($"/Rodzina/Osoba[Osoba_id='{osobaId}']");
                        if (osobaNode != null)
                        {
                            osobaNode.ParentNode.RemoveChild(osobaNode);
                        }
                        else
                        {
                            transaction.Rollback();
                            return false; // nie znaleziono osoby
                        }

                        // 6. Zapisz zmodyfikowany XML do bazy
                        using (SqlCommand updateCmd = new SqlCommand("UPDATE DrzewaRodzinne SET StrukturaXML = @xml WHERE DrzewoID = @DrzewoID", connection, transaction))
                        {
                            updateCmd.Parameters.AddWithValue("@xml", xmlDoc.OuterXml);
                            updateCmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                            updateCmd.ExecuteNonQuery();
                        }

                        // 7. Commit transakcji
                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        return false;
                    }
                }
            }
        }


        public DataTable GetAllPersons(int drzewoId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT 
                        T.Osoba.value('(Osoba_id)[1]', 'int') AS ID,
                        T.Osoba.value('(Imie)[1]', 'nvarchar(100)') AS Imie,
                        T.Osoba.value('(Nazwisko)[1]', 'nvarchar(100)') AS Nazwisko,
                        T.Osoba.value('(Plec)[1]', 'nvarchar(20)') AS Plec,
                        T.Osoba.value('(Ojciec_id)[1]', 'nvarchar(50)') AS Ojciec_id,
                        T.Osoba.value('(Matka_id)[1]', 'nvarchar(50)') AS Matka_id,
                        T.Osoba.value('(Urodziny)[1]', 'nvarchar(50)') AS Urodziny,
                        T.Osoba.value('(Smierc)[1]', 'nvarchar(50)') AS Smierc
                    FROM DrzewaRodzinne
                    CROSS APPLY StrukturaXML.nodes('/Rodzina/Osoba') AS T(Osoba)
                    WHERE DrzewoID = @DrzewoID",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        return dataTable;
                    }
                }
            }
        }


        public DataTable GetParents(int drzewoId, int osobaId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (SqlCommand cmd = new SqlCommand(
                    @"WITH ParentIDs AS (
                        SELECT
                            T.Osoba.value('(Ojciec_id)[1]', 'nvarchar(50)') AS Ojciec_id,
                            T.Osoba.value('(Matka_id)[1]', 'nvarchar(50)') AS Matka_id
                        FROM DrzewaRodzinne
                        CROSS APPLY StrukturaXML.nodes('/Rodzina/Osoba') AS T(Osoba)
                        WHERE DrzewoID = @DrzewoID
                        AND T.Osoba.value('(Osoba_id)[1]', 'int') = @OsobaID
                    )
                    SELECT 
                        T.Osoba.value('(Osoba_id)[1]', 'int') AS ID,
                        T.Osoba.value('(Imie)[1]', 'nvarchar(100)') AS Imie,
                        T.Osoba.value('(Nazwisko)[1]', 'nvarchar(100)') AS Nazwisko,
                        T.Osoba.value('(Plec)[1]', 'nvarchar(20)') AS Plec,
                        T.Osoba.value('(Ojciec_id)[1]', 'nvarchar(50)') AS Ojciec_id,
                        T.Osoba.value('(Matka_id)[1]', 'nvarchar(50)') AS Matka_id,
                        T.Osoba.value('(Urodziny)[1]', 'nvarchar(50)') AS Urodziny,
                        T.Osoba.value('(Smierc)[1]', 'nvarchar(50)') AS Smierc
                    FROM DrzewaRodzinne
                    CROSS APPLY StrukturaXML.nodes('/Rodzina/Osoba') AS T(Osoba)
                    JOIN ParentIDs ON 
                        T.Osoba.value('(Osoba_id)[1]', 'nvarchar(50)') = ParentIDs.Ojciec_id
                        OR T.Osoba.value('(Osoba_id)[1]', 'nvarchar(50)') = ParentIDs.Matka_id
                    WHERE DrzewoID = @DrzewoID",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                    cmd.Parameters.AddWithValue("@OsobaID", osobaId);

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        return dataTable;
                    }
                }
            }
        }

        public DataTable GetChildren(int drzewoId, int osobaId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT 
                        T.Osoba.value('(Osoba_id)[1]', 'int') AS ID,
                        T.Osoba.value('(Imie)[1]', 'nvarchar(100)') AS Imie,
                        T.Osoba.value('(Nazwisko)[1]', 'nvarchar(100)') AS Nazwisko,
                        T.Osoba.value('(Plec)[1]', 'nvarchar(20)') AS Plec,
                        T.Osoba.value('(Ojciec_id)[1]', 'nvarchar(50)') AS Ojciec_id,
                        T.Osoba.value('(Matka_id)[1]', 'nvarchar(50)') AS Matka_id,
                        T.Osoba.value('(Urodziny)[1]', 'nvarchar(50)') AS Urodziny,
                        T.Osoba.value('(Smierc)[1]', 'nvarchar(50)') AS Smierc
                    FROM DrzewaRodzinne
                    CROSS APPLY StrukturaXML.nodes('/Rodzina/Osoba') AS T(Osoba)
                    WHERE DrzewoID = @DrzewoID
                    AND (
                        T.Osoba.value('(Ojciec_id)[1]', 'nvarchar(50)') = @OsobaID
                        OR T.Osoba.value('(Matka_id)[1]', 'nvarchar(50)') = @OsobaID
                    )",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                    cmd.Parameters.AddWithValue("@OsobaID", osobaId.ToString());

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        return dataTable;
                    }
                }
            }
        }

        public string ExportTreeToXml(int drzewoId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (SqlCommand cmd = new SqlCommand(
                    "SELECT StrukturaXML FROM DrzewaRodzinne WHERE DrzewoID = @DrzewoID",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);

                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        return result.ToString();
                    }

                    return string.Empty;
                }
            }
        }

        public int ImportTreeFromXml(string nazwa, string xml)
        {
            // Sprawdzamy czy XML jest poprawny
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);

                // Sprawdzamy czy korzeń to <Rodzina>
                if (doc.DocumentElement.Name != "Rodzina")
                {
                    throw new Exception("Niepoprawny format XML. Korzeń powinien być <Rodzina>.");
                }
            }
            catch (Exception)
            {
                throw new Exception("Niepoprawny format XML.");
            }

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                // Dodajemy nowe drzewo do bazy
                using (SqlCommand cmd = new SqlCommand(
                    "INSERT INTO DrzewaRodzinne (Nazwa, StrukturaXML) VALUES (@Nazwa, @StrukturaXML); SELECT SCOPE_IDENTITY();",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@Nazwa", nazwa);
                    cmd.Parameters.AddWithValue("@StrukturaXML", xml);

                    // Pobieramy ID utworzonego drzewa
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }


        public List<int> GetPersonIds(int drzewoId)
        {
            List<int> personIds = new List<int>();

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT 
                        T.Osoba.value('(Osoba_id)[1]', 'int') AS ID
                    FROM DrzewaRodzinne
                    CROSS APPLY StrukturaXML.nodes('/Rodzina/Osoba') AS T(Osoba)
                    WHERE DrzewoID = @DrzewoID",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            personIds.Add(reader.GetInt32(0));
                        }
                    }
                }
            }

            return personIds;
        }


        public DataTable GetPersonById(int drzewoId, int osobaId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT 
                T.Osoba.value('(Osoba_id)[1]', 'int') AS ID,
                T.Osoba.value('(Imie)[1]', 'nvarchar(100)') AS Imie,
                T.Osoba.value('(Nazwisko)[1]', 'nvarchar(100)') AS Nazwisko,
                T.Osoba.value('(Plec)[1]', 'nvarchar(20)') AS Plec,
                T.Osoba.value('(Ojciec_id)[1]', 'nvarchar(50)') AS Ojciec_id,
                T.Osoba.value('(Matka_id)[1]', 'nvarchar(50)') AS Matka_id,
                T.Osoba.value('(Urodziny)[1]', 'nvarchar(50)') AS Urodziny,
                T.Osoba.value('(Smierc)[1]', 'nvarchar(50)') AS Smierc
            FROM DrzewaRodzinne
            CROSS APPLY StrukturaXML.nodes('/Rodzina/Osoba') AS T(Osoba)
            WHERE DrzewoID = @DrzewoID
            AND T.Osoba.value('(Osoba_id)[1]', 'int') = @OsobaID",
                    connection))
                {
                    cmd.Parameters.AddWithValue("@DrzewoID", drzewoId);
                    cmd.Parameters.AddWithValue("@OsobaID", osobaId);

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        return dataTable;
                    }
                }
            }
        }

    }
}
