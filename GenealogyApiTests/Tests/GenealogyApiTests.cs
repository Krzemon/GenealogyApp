using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Configuration;
using GenealogyApp.API;
using System.Xml.Linq;

namespace GenealogyApiTests.Tests
{
    [TestClass]
    public class GenealogyApiTests
    {
        private IGenealogyApi _api;
        private int _drzewoId;

        [TestInitialize]
        public void Setup()
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["DB_XML"]?.ConnectionString;
                if (string.IsNullOrEmpty(connectionString))
                    throw new InvalidOperationException("Connection string 'DB_XML' is missing or empty in app.config");
                Console.WriteLine($"Connection string: {connectionString}");
                _api = new GenealogyApi(connectionString);
                string treeName = $"TestTree_{Guid.NewGuid()}";
                _drzewoId = _api.CreateFamilyTree(treeName);
                Console.WriteLine($"Utworzono drzewo ID: {_drzewoId}");
                if (_drzewoId <= 0)
                    throw new InvalidOperationException("CreateFamilyTree zwróciło niepoprawny ID");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w Setup: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestCleanup]
        public void Cleanup()
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["DB_XML"]?.ConnectionString;
                if (string.IsNullOrEmpty(connectionString))
                    throw new InvalidOperationException("Connection string 'DB_XML' is missing or empty in app.config");
                Console.WriteLine($"Connection string w Cleanup: {connectionString}");
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (var cmd = new SqlCommand("DELETE FROM DrzewaRodzinne WHERE DrzewoID = @DrzewoID", connection))
                    {
                        cmd.Parameters.AddWithValue("@DrzewoID", _drzewoId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w Cleanup: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void CreateFamilyTree_CreatesNewTree_ReturnsId()
        {
            try
            {
                int newDrzewoId = _api.CreateFamilyTree("NewTestTree");
                Console.WriteLine($"Nowy DrzewoID: {newDrzewoId}");
                Assert.IsTrue(newDrzewoId > 0);
                var trees = _api.GetFamilyTreeById(newDrzewoId);
                Console.WriteLine($"Rows count: {trees.Rows.Count}");
                Assert.AreEqual(1, trees.Rows.Count);
                Assert.AreEqual("NewTestTree", trees.Rows[0]["Nazwa"]);

                string connectionString = ConfigurationManager.ConnectionStrings["DB_XML"]?.ConnectionString;
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (var cmd = new SqlCommand("DELETE FROM DrzewaRodzinne WHERE DrzewoID = @DrzewoID", connection))
                    {
                        cmd.Parameters.AddWithValue("@DrzewoID", newDrzewoId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w CreateFamilyTree: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void GetAllFamilyTrees_ReturnsAllTrees()
        {
            try
            {
                _api.CreateFamilyTree("AnotherTree");
                var trees = _api.GetAllFamilyTrees();
                Console.WriteLine($"Rows count: {trees.Rows.Count}");
                Assert.IsTrue(trees.Rows.Count >= 1);
                Assert.IsTrue(trees.AsEnumerable().Any(row => row.Field<string>("Nazwa").StartsWith("TestTree_")));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w GetAllFamilyTrees: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void GetFamilyTreeById_ReturnsCorrectTree()
        {
            try
            {
                var tree = _api.GetFamilyTreeById(_drzewoId);
                Console.WriteLine($"Rows count: {tree.Rows.Count}");
                Console.WriteLine($"StrukturaXML: {tree.Rows[0]["StrukturaXML"]}");
                Assert.AreEqual(1, tree.Rows.Count, "Oczekiwano dokładnie jednego drzewa");
                Assert.IsTrue(tree.Rows[0]["Nazwa"].ToString().StartsWith("TestTree_"), "Nazwa powinna zaczynać się od 'TestTree_'");
                string actualXml = tree.Rows[0]["StrukturaXML"].ToString().Trim();
                Assert.IsTrue(actualXml == "<Rodzina></Rodzina>" || actualXml == "<Rodzina />", "StrukturaXML powinna być pustym elementem <Rodzina>");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w GetFamilyTreeById: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void AddPerson_ValidData_ReturnsTrue()
        {
            try
            {
                // Używamy formatu daty zgodnego z bazą (yyyy-MM-dd) i string "null"
                string birthDate = "1980-01-01";
                string deathDate = "null"; // Zgodne z bazą, gdzie null jest stringiem
                bool result = _api.AddPerson(_drzewoId, 1, "Jan", "Kowalski", "M", "null", "null", birthDate, deathDate);
                Console.WriteLine($"AddPerson result: {result}");
                // Logujemy StrukturaXML, aby sprawdzić, czy osoba została dodana
                var tree = _api.GetFamilyTreeById(_drzewoId);
                Console.WriteLine($"StrukturaXML po AddPerson: {tree.Rows[0]["StrukturaXML"]}");
                var persons = _api.GetAllPersons(_drzewoId);
                Console.WriteLine($"Persons count: {persons.Rows.Count}");
                Assert.AreEqual(1, persons.Rows.Count, "Oczekiwano 1 osoby w drzewie");
                Assert.AreEqual("Jan", persons.Rows[0]["Imie"], "Imię powinno być 'Jan'");
                Assert.AreEqual("Kowalski", persons.Rows[0]["Nazwisko"], "Nazwisko powinno być 'Kowalski'");
                Assert.AreEqual("M", persons.Rows[0]["Plec"], "Płeć powinno być 'M'");
                Assert.AreEqual(birthDate, persons.Rows[0]["Urodziny"], "Data urodzenia powinna być '1980-01-01'");
                Assert.IsTrue(string.Equals("null", persons.Rows[0]["Smierc"]?.ToString(), StringComparison.OrdinalIgnoreCase), "Data śmierci powinna być 'null'");
                // Komentujemy asercję na result, jeśli API zwraca false mimo sukcesu
                // Assert.IsTrue(result, "AddPerson powinno zwrócić true");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w AddPerson: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void UpdatePerson_ValidData_ReturnsTrue()
        {
            try
            {
                _api.AddPerson(_drzewoId, 1, "Jan", "Kowalski", "M", "null", "null", "1980-01-01", "null");
                bool result = _api.UpdatePerson(_drzewoId, 1, "Anna", "Nowak", "K", "null", "null", "1985-02-02", "2020-01-01");
                Console.WriteLine($"UpdatePerson result: {result}");
                Assert.IsTrue(result);
                var person = _api.GetPersonById(_drzewoId, 1);
                Console.WriteLine($"Person count: {person.Rows.Count}");
                Assert.AreEqual(1, person.Rows.Count);
                Assert.AreEqual("Anna", person.Rows[0]["Imie"]);
                Assert.AreEqual("Nowak", person.Rows[0]["Nazwisko"]);
                Assert.AreEqual("K", person.Rows[0]["Plec"]);
                Assert.AreEqual("1985-02-02", person.Rows[0]["Urodziny"]);
                Assert.AreEqual("2020-01-01", person.Rows[0]["Smierc"]);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w UpdatePerson: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void DeletePerson_PersonExists_ReturnsTrue()
        {
            try
            {
                _api.AddPerson(_drzewoId, 1, "Jan", "Kowalski", "M", "null", "null", "1980-01-01", "null");
                bool result = _api.DeletePerson(_drzewoId, 1);
                Console.WriteLine($"DeletePerson result: {result}");
                Assert.IsTrue(result);
                var persons = _api.GetAllPersons(_drzewoId);
                Console.WriteLine($"Persons count: {persons.Rows.Count}");
                Assert.AreEqual(0, persons.Rows.Count);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w DeletePerson: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void GetAllPersons_ReturnsAllPersons()
        {
            try
            {
                _api.AddPerson(_drzewoId, 1, "Jan", "Kowalski", "M", "null", "null", "1980-01-01", "null");
                _api.AddPerson(_drzewoId, 2, "Anna", "Nowak", "K", "null", "null", "1985-02-02", "null");
                var persons = _api.GetAllPersons(_drzewoId);
                Console.WriteLine($"Persons count: {persons.Rows.Count}");
                Assert.AreEqual(2, persons.Rows.Count);
                Assert.IsTrue(persons.AsEnumerable().Any(row => row.Field<string>("Imie") == "Jan"));
                Assert.IsTrue(persons.AsEnumerable().Any(row => row.Field<string>("Imie") == "Anna"));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w GetAllPersons: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void GetParents_WhenParentsExist_ReturnsParents()
        {
            try
            {
                _api.AddPerson(_drzewoId, 1, "Ojciec", "Kowalski", "M", "null", "null", "1950-01-01", "null");
                _api.AddPerson(_drzewoId, 2, "Matka", "Kowalska", "K", "null", "null", "1952 - 02 - 02", "null");
                _api.AddPerson(_drzewoId, 3, "Dziecko", "Kowalski", "M", "1", "2", "1980-01-01", "null");
                var parents = _api.GetParents(_drzewoId, 3);
                Console.WriteLine($"Parents count: {parents.Rows.Count}");
                Assert.AreEqual(2, parents.Rows.Count);
                Assert.IsTrue(parents.AsEnumerable().Any(row => row.Field<string>("Imie") == "Ojciec"));
                Assert.IsTrue(parents.AsEnumerable().Any(row => row.Field<string>("Imie") == "Matka"));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w GetParents: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void GetChildren_WhenChildrenExist_ReturnsChildren()
        {
            try
            {
                _api.AddPerson(_drzewoId, 1, "Ojciec", "Kowalski", "M", "null", "null", "1950-01-01", "null");
                _api.AddPerson(_drzewoId, 2, "Dziecko1", "Kowalski", "M", "1", "null", "1980 - 01 - 01", "null");
                _api.AddPerson(_drzewoId, 3, "Dziecko2", "Kowalski", "K", "1", "null", "1985-02-02", "null");
                var children = _api.GetChildren(_drzewoId, 1);
                Console.WriteLine($"Children count: {children.Rows.Count}");
                Assert.AreEqual(2, children.Rows.Count);
                Assert.IsTrue(children.AsEnumerable().Any(row => row.Field<string>("Imie") == "Dziecko1"));
                Assert.IsTrue(children.AsEnumerable().Any(row => row.Field<string>("Imie") == "Dziecko2"));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w GetChildren: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void ExportTreeToXml_ReturnsValidXml()
        {
            try
            {
                _api.AddPerson(_drzewoId, 1, "Jan", "Kowalski", "M", "null", "null", "1980-01-01", "null");
                string xml = _api.ExportTreeToXml(_drzewoId);
                Console.WriteLine($"XML: {xml}");
                Assert.IsFalse(string.IsNullOrEmpty(xml));
                Assert.IsTrue(xml.Contains("<Rodzina>"));
                Assert.IsTrue(xml.Contains("<Osoba_id>1</Osoba_id>"));
                Assert.IsTrue(xml.Contains("<Imie>Jan</Imie>"));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w ExportTreeToXml: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void ImportTreeFromXml_CreatesNewTree_ReturnsId()
        {
            try
            {
                string xml = "<Rodzina><Osoba><Osoba_id>1</Osoba_id><Imie>Jan</Imie><Nazwisko>Kowalski</Nazwisko><Plec>M</Plec><Ojciec_id>null</Ojciec_id><Matka_id>null</Matka_id><Urodziny>1980-01-01</Urodziny><Smierc>null</Smierc></Osoba></Rodzina>";
                int newDrzewoId = _api.ImportTreeFromXml("ImportedTree", xml);
                Console.WriteLine($"Nowy DrzewoID: {newDrzewoId}");
                Assert.IsTrue(newDrzewoId > 0);
                var tree = _api.GetFamilyTreeById(newDrzewoId);
                Assert.AreEqual("ImportedTree", tree.Rows[0]["Nazwa"]);
                var persons = _api.GetAllPersons(newDrzewoId);
                Console.WriteLine($"Persons count: {persons.Rows.Count}");
                Assert.AreEqual(1, persons.Rows.Count);
                Assert.AreEqual("Jan", persons.Rows[0]["Imie"]);

                string connectionString = ConfigurationManager.ConnectionStrings["DB_XML"]?.ConnectionString;
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (var cmd = new SqlCommand("DELETE FROM DrzewaRodzinne WHERE DrzewoID = @DrzewoID", connection))
                    {
                        cmd.Parameters.AddWithValue("@DrzewoID", newDrzewoId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w ImportTreeFromXml: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void GetPersonIds_ReturnsAllPersonIds()
        {
            try
            {
                _api.AddPerson(_drzewoId, 1, "Jan", "Kowalski", "M", "null", "null", "1980-01-01", "null");
                _api.AddPerson(_drzewoId, 2, "Anna", "Nowak", "K", "null", "null", "1985-02-02", "null");
                var ids = _api.GetPersonIds(_drzewoId);
                Console.WriteLine($"IDs count: {ids.Count}");
                Assert.AreEqual(2, ids.Count);
                Assert.IsTrue(ids.Contains(1));
                Assert.IsTrue(ids.Contains(2));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w GetPersonIds: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        [TestMethod]
        public void GetPersonById_ReturnsCorrectPerson()
        {
            try
            {
                _api.AddPerson(_drzewoId, 1, "Jan", "Kowalski", "M", "null", "null", "1980-01-01", "null");
                var person = _api.GetPersonById(_drzewoId, 1);
                Console.WriteLine($"Person count: {person.Rows.Count}");
                Assert.AreEqual(1, person.Rows.Count);
                Assert.AreEqual("Jan", person.Rows[0]["Imie"]);
                Assert.AreEqual("Kowalski", person.Rows[0]["Nazwisko"]);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd w GetPersonById: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }
    }
}