IF DB_ID('DB_XML') IS NULL
BEGIN
    CREATE DATABASE DB_XML;
END
GO

USE DB_XML;
GO

-- Tworzenie tabeli przechowuj¹cej drzewa rodzinne jako XML
CREATE TABLE DrzewaRodzinne (
    DrzewoID INT IDENTITY(1,1) PRIMARY KEY,
    Nazwa NVARCHAR(100) NOT NULL,
    StrukturaXML XML NOT NULL
);
GO

-- Przyk³adowy dokument XML opakowany w jeden korzeñ <Rodzina>
DECLARE @RodzinaXML XML;
SET @RodzinaXML = '
<Rodzina>
    <Osoba>
        <Osoba_id>1</Osoba_id>
        <Imie>Andrzej</Imie>
        <Nazwisko>Kowalski</Nazwisko>
        <Plec>M</Plec>
		<Urodziny>1939-09-01</Urodziny>
        <Smierc>1985-12-01</Smierc>
        <Matka_id>null</Matka_id>
        <Ojciec_id>null</Ojciec_id>
    </Osoba>
    <Osoba>
        <Osoba_id>2</Osoba_id>
        <Imie>Halina</Imie>
        <Nazwisko>Kowalska</Nazwisko>
        <Plec>K</Plec>
        <Ojciec_id>null</Ojciec_id>
        <Matka_id>null</Matka_id>
        <Urodziny>1945-04-03</Urodziny>
        <Smierc>1995-03-05</Smierc>
    </Osoba>
    <Osoba>
        <Osoba_id>3</Osoba_id>
        <Imie>Karol</Imie>
        <Nazwisko>Kasztan</Nazwisko>
        <Plec>M</Plec>
        <Ojciec_id>null</Ojciec_id>
        <Matka_id>null</Matka_id>
        <Urodziny>1944-04-06</Urodziny>
        <Smierc>1998-02-03</Smierc>
    </Osoba>
    <Osoba>
        <Osoba_id>4</Osoba_id>
        <Imie>Katarzyna</Imie>
        <Nazwisko>Kasztan</Nazwisko>
        <Plec>K</Plec>
        <Ojciec_id>null</Ojciec_id>
        <Matka_id>null</Matka_id>
        <Urodziny>1943-07-05</Urodziny>
        <Smierc>null</Smierc>
    </Osoba>
    <Osoba>
        <Osoba_id>5</Osoba_id>
        <Imie>Monika</Imie>
        <Nazwisko>Kowalska</Nazwisko>
        <Plec>K</Plec>
        <Ojciec_id>1</Ojciec_id>
        <Matka_id>2</Matka_id>
        <Urodziny>1974-10-15</Urodziny>
        <Smierc>null</Smierc>
    </Osoba>
    <Osoba>
        <Osoba_id>6</Osoba_id>
        <Imie>Zuzanna</Imie>
        <Nazwisko>Kowalska</Nazwisko>
        <Plec>K</Plec>
        <Ojciec_id>1</Ojciec_id>
        <Matka_id>2</Matka_id>
        <Urodziny>1976-07-12</Urodziny>
        <Smierc>null</Smierc>
    </Osoba>
    <Osoba>
        <Osoba_id>7</Osoba_id>
        <Imie>Grzegorz</Imie>
        <Nazwisko>Kasztan</Nazwisko>
        <Plec>M</Plec>
        <Ojciec_id>3</Ojciec_id>
        <Matka_id>4</Matka_id>
        <Urodziny>1972-02-10</Urodziny>
        <Smierc>null</Smierc>
    </Osoba>
    <Osoba>
        <Osoba_id>8</Osoba_id>
        <Imie>Brajan</Imie>
        <Nazwisko>Kasztan</Nazwisko>
        <Plec>M</Plec>
        <Ojciec_id>7</Ojciec_id>
        <Matka_id>5</Matka_id>
        <Urodziny>2007-06-01</Urodziny>
        <Smierc>null</Smierc>
    </Osoba>
</Rodzina>
';


INSERT INTO DrzewaRodzinne (Nazwa, StrukturaXML)
VALUES ('Rodzina Kasztanow', @RodzinaXML);
GO

SELECT * FROM DrzewaRodzinne; 