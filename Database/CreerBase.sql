IF DB_ID('HotelDB') IS NULL CREATE DATABASE HotelDB;
GO
USE HotelDB;
GO

CREATE TABLE Utilisateurs (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  Nom NVARCHAR(100) NOT NULL,
  Prenom NVARCHAR(100) NOT NULL,
  Email NVARCHAR(150) NOT NULL UNIQUE,
  MotDePasseHash NVARCHAR(100) NOT NULL,
  Role NVARCHAR(20) NOT NULL CHECK (Role IN ('Admin','Employe')),
  Actif BIT NOT NULL DEFAULT 1,
  DateCreation DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE Clients (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  Nom NVARCHAR(100) NOT NULL,
  Prenom NVARCHAR(100) NOT NULL,
  Email NVARCHAR(150) NOT NULL UNIQUE,
  Telephone NVARCHAR(30) NULL,
  MotDePasseHash NVARCHAR(100) NULL,
  Adresse NVARCHAR(200) NULL,
  Ville NVARCHAR(100) NULL,
  Pays NVARCHAR(100) NULL,
  DateCreation DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE TypesChambre (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  Nom NVARCHAR(100) NOT NULL UNIQUE,
  Description NVARCHAR(500) NULL,
  Capacite INT NOT NULL CHECK (Capacite > 0),
  PrixBase DECIMAL(10,2) NOT NULL CHECK (PrixBase >= 0)
);

CREATE TABLE ImagesChambre (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  TypeChambreId INT NOT NULL
    REFERENCES TypesChambre(Id) ON DELETE CASCADE,
  Chemin NVARCHAR(300) NOT NULL,
  EstPrincipale BIT NOT NULL DEFAULT 0
);

CREATE TABLE Tarifs (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  TypeChambreId INT NOT NULL
    REFERENCES TypesChambre(Id) ON DELETE CASCADE,
  DateDebut DATE NOT NULL,
  DateFin DATE NOT NULL,
  PrixNuit DECIMAL(10,2) NOT NULL CHECK (PrixNuit >= 0),
  Libelle NVARCHAR(100) NULL,
  CHECK (DateFin >= DateDebut)
);

CREATE TABLE Chambres (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  Numero NVARCHAR(10) NOT NULL UNIQUE,
  Etage INT NOT NULL,
  TypeChambreId INT NOT NULL REFERENCES TypesChambre(Id),
  Statut NVARCHAR(20) NOT NULL DEFAULT 'Disponible'
    CHECK (Statut IN ('Disponible','Occupee','Maintenance'))
);

CREATE TABLE Indisponibilites (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  ChambreId INT NOT NULL
    REFERENCES Chambres(Id) ON DELETE CASCADE,
  DateDebut DATE NOT NULL,
  DateFin DATE NOT NULL,
  Motif NVARCHAR(200) NULL,
  CHECK (DateFin >= DateDebut)
);

CREATE TABLE Reservations (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  CodeReservation NVARCHAR(30) NOT NULL UNIQUE,
  ClientId INT NOT NULL REFERENCES Clients(Id),
  ChambreId INT NOT NULL REFERENCES Chambres(Id),
  DateArrivee DATE NOT NULL,
  DateDepart DATE NOT NULL,
  NbPersonnes INT NOT NULL CHECK (NbPersonnes > 0),
  Statut NVARCHAR(20) NOT NULL DEFAULT 'EnAttente'
    CHECK (Statut IN ('EnAttente','Confirmee','Annulee','Terminee')),
  PrixTotal DECIMAL(10,2) NOT NULL,
  DateCreation DATETIME NOT NULL DEFAULT GETDATE(),
  CreeParUtilisateurId INT NULL REFERENCES Utilisateurs(Id),
  CHECK (DateDepart > DateArrivee)
);

CREATE TABLE Paiements (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  ReservationId INT NOT NULL REFERENCES Reservations(Id),
  Montant DECIMAL(10,2) NOT NULL CHECK (Montant > 0),
  Mode NVARCHAR(20) NOT NULL
    CHECK (Mode IN ('Especes','Carte','Virement')),
  Statut NVARCHAR(20) NOT NULL DEFAULT 'Valide'
    CHECK (Statut IN ('Valide','Rembourse')),
  DatePaiement DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- Données de départ (mot de passe de test : Admin123!)
INSERT INTO Utilisateurs (Nom, Prenom, Email, MotDePasseHash, Role)
VALUES ('Admin', 'Hotel', 'admin@hotel.ma',
  '3eb3fe66b31e3b4d10fa70b5cad49c7112294af6ae4e476a1c405155d45aa121', 'Admin');
INSERT INTO Clients (Nom, Prenom, Email, Telephone, MotDePasseHash)
VALUES ('Test', 'Client', 'client@hotel.ma', '0600000000',
  '3eb3fe66b31e3b4d10fa70b5cad49c7112294af6ae4e476a1c405155d45aa121');
INSERT INTO TypesChambre (Nom, Description, Capacite, PrixBase) VALUES
  ('Simple', 'Chambre pour une personne', 1, 300),
  ('Double', 'Chambre pour deux personnes', 2, 500),
  ('Suite', 'Suite familiale', 4, 1200);
INSERT INTO Chambres (Numero, Etage, TypeChambreId) VALUES
  ('101', 1, 1), ('102', 1, 1), ('201', 2, 2),
  ('202', 2, 2), ('301', 3, 3), ('302', 3, 3);
GO
