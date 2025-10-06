using System;
using System.Collections.Generic;
using System.Data;

namespace GenealogyApp.API
{
    /// <summary>
    /// Interfejs API do zarządzania drzewami genealogicznymi
    /// </summary>
    public interface IGenealogyApi
    {
        /// <summary>
        /// Tworzy nowe drzewo genealogiczne
        /// </summary>
        /// <param name="nazwa">Nazwa drzewa genealogicznego</param>
        /// <returns>ID utworzonego drzewa</returns>
        int CreateFamilyTree(string nazwa);

        /// <summary>
        /// Pobiera listę wszystkich drzew genealogicznych
        /// </summary>
        /// <returns>DataTable zawierająca listę drzew</returns>
        DataTable GetAllFamilyTrees();

        /// <summary>
        /// Pobiera dane drzewa genealogicznego o podanym ID
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <returns>DataTable zawierająca dane drzewa</returns>
        DataTable GetFamilyTreeById(int drzewoId);

        /// <summary>
        /// Dodaje nową osobę do drzewa genealogicznego
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <param name="osobaId">ID osoby</param>
        /// <param name="imie">Imię osoby</param>
        /// <param name="nazwisko">Nazwisko osoby</param>
        /// <param name="plec">Płeć osoby</param>
        /// <param name="ojciecId">ID ojca (null jeśli brak)</param>
        /// <param name="matkaId">ID matki (null jeśli brak)</param>
        /// <param name="dataUrodzenia">Data urodzenia</param>
        /// <param name="dataSmierci">Data śmierci (null jeśli osoba żyje)</param>
        /// <returns>True jeśli operacja się powiodła</returns>
        bool AddPerson(int drzewoId, int osobaId, string imie, string nazwisko, string plec,
                      string ojciecId, string matkaId, string dataUrodzenia, string dataSmierci);

        /// <summary>
        /// Aktualizuje dane osoby w drzewie genealogicznym.
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <param name="osobaId">ID osoby do aktualizacji</param>
        /// <param name="imie">Nowe imię osoby</param>
        /// <param name="nazwisko">Nowe nazwisko osoby</param>
        /// <param name="dataUrodzenia">Data urodzenia osoby (może być null)</param>
        /// <param name="dataSmierci">Data śmierci osoby (może być null)</param>
        /// <param name="plec">Płeć osoby (np. "M" lub "K")</param>
        /// <param name="ojciecId">ID ojca (może być null)</param>
        /// <param name="matkaId">ID matki (może być null)</param>
        /// <returns>True jeśli operacja się powiodła</returns>
        bool UpdatePerson(int drzewoId, int osobaId, string imie, string nazwisko, string plec,
                                 string ojciecId, string matkaId, string dataUrodzenia, string dataSmierci);

        /// <summary>
        /// Usuwa osobę z drzewa genealogicznego
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <param name="osobaId">ID osoby do usunięcia</param>
        /// <returns>True jeśli operacja się powiodła</returns>
        bool DeletePerson(int drzewoId, int osobaId);

        /// <summary>
        /// Pobiera listę wszystkich osób w drzewie genealogicznym
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <returns>DataTable zawierająca listę osób</returns>
        DataTable GetAllPersons(int drzewoId);

        /// <summary>
        /// Pobiera dane rodziców osoby
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <param name="osobaId">ID osoby</param>
        /// <returns>DataTable zawierająca dane rodziców</returns>
        DataTable GetParents(int drzewoId, int osobaId);

        /// <summary>
        /// Pobiera dane dzieci osoby
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <param name="osobaId">ID osoby</param>
        /// <returns>DataTable zawierająca dane dzieci</returns>
        DataTable GetChildren(int drzewoId, int osobaId);

        /// <summary>
        /// Eksportuje drzewo genealogiczne do XML
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <returns>String zawierający XML</returns>
        string ExportTreeToXml(int drzewoId);

        /// <summary>
        /// Importuje drzewo genealogiczne z XML
        /// </summary>
        /// <param name="nazwa">Nazwa drzewa genealogicznego</param>
        /// <param name="xml">String zawierający XML</param>
        /// <returns>ID utworzonego drzewa</returns>
        int ImportTreeFromXml(string nazwa, string xml);

        /// <summary>
        /// Pobiera listę ID wszystkich osób w drzewie genealogicznym
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <returns>Lista ID osób</returns>
        List<int> GetPersonIds(int drzewoId);

        /// <summary>
        /// Pobiera dane osoby o podanym ID w drzewie genealogicznym
        /// </summary>
        /// <param name="drzewoId">ID drzewa genealogicznego</param>
        /// <param name="osobaId">ID osoby</param>
        /// <returns>DataTable zawierająca dane osoby</returns>
        DataTable GetPersonById(int drzewoId, int osobaId);
    }
}
