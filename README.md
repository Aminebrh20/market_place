# Marketplace (C# WinForms + SQL Server)

Application de bureau où les utilisateurs peuvent **vendre** et **acheter** toutes sortes d'articles.

## Fonctionnalités

- **Comptes** : inscription, connexion, profil, changement de mot de passe (mots de passe hachés en PBKDF2-SHA256).
- **Acheter** : liste des annonces avec recherche par mot-clé, catégorie, fourchette de prix, ville, et tri (récentes, prix croissant/décroissant). Double-clic pour ouvrir la fiche.
- **Fiche annonce** : photo, prix, état, stock, vendeur ; achat avec quantité et adresse ; bouton « Contacter le vendeur ».
- **Vendre** : création et modification d'annonces (titre, catégorie, prix, quantité, état, ville, description, photo).
- **Mes annonces** : modifier, retirer / remettre en vente, supprimer (une annonce déjà commandée est retirée plutôt que supprimée).
- **Mes achats** : historique des commandes, annulation tant qu'elles sont « En attente » (le stock est rendu).
- **Mes ventes** : commandes reçues, changement de statut (Expédiée, Livrée, Annulée).
- **Messages** : discussions acheteur / vendeur par annonce, compteur de messages non lus.

Les achats sont faits dans une transaction SQL : le stock est vérifié et décrémenté, l'annonce passe « Vendue » quand il tombe à 0.

## Prérequis

- Windows, Visual Studio 2022 ou plus récent (charge de travail « Développement .NET Desktop »)
- .NET Framework 4.7.2
- SQL Server (Express ou LocalDB)

## Démarrage

1. Ouvrir `market_place.slnx` dans Visual Studio.
2. Vérifier la chaîne de connexion `MarketPlaceDb` dans `market_place/App.config`.
   Par défaut : `Data Source=.\SQLEXPRESS;Initial Catalog=MarketPlaceDb;Integrated Security=True`.
   Pour LocalDB : `Data Source=(localdb)\MSSQLLocalDB;...`.
3. Lancer (F5). **Au premier démarrage, la base `MarketPlaceDb` et ses tables sont créées automatiquement**
   à partir de `Database/MarketPlaceDb.sql`. Le script peut aussi être exécuté à la main dans SSMS.
4. Créer un compte, publier une annonce, puis créer un second compte pour l'acheter.

## Structure

```
Database/MarketPlaceDb.sql     Schéma SQL Server (Users, Categories, Listings, Orders, Messages) + catégories
market_place/
  Program.cs                   Création de la base, puis connexion -> fenêtre principale
  App.config                   Chaîne de connexion
  Models/Models.cs             Classes métier (User, Listing, Order, Message…)
  Data/                        Accès aux données en ADO.NET (requêtes paramétrées)
  Services/                    Authentification et hachage des mots de passe
  Forms/                       Fenêtres WinForms (connexion, inscription, principale, annonce, messages, profil)
```
