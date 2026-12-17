# Marketplace (C# WinForms + SQL Server)

Application de bureau où les utilisateurs peuvent **vendre** et **acheter** toutes sortes d'articles.

## Fonctionnalités

- **Comptes** : inscription, connexion, profil, changement de mot de passe (mots de passe hachés en PBKDF2-SHA256).
- **Acheter** : annonces affichées en cartes avec photo (clic pour ouvrir), recherche par mot-clé, catégorie, fourchette de prix, ville, et tri (récentes, prix croissant/décroissant).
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
4. Se connecter avec un compte de démonstration (voir ci-dessous) ou créer un compte.

## Comptes de démonstration

Au premier lancement, 4 vendeurs marocains et 11 annonces avec photos sont ajoutés automatiquement
(`Data/DemoDataSeeder.cs`, photos dans `Database/SeedImages`). Mot de passe commun : `Maroc2026!`

| Utilisateur | Ville | Annonces |
|---|---|---|
| `Youssef.ElAmrani` | Casablanca | iPhone 13 Pro, PC portable Lenovo, PlayStation 5 |
| `FatimaZahra.Bennani` | Rabat | Caftan brodé, service à thé, djellaba |
| `Karim.Tazi` | Marrakech | Tapis berbère, babouches, Dacia Logan |
| `Salma.Idrissi` | Fès | Tajines de Safi, VTT |

**La connexion est sensible à la casse** : `Karim.Tazi` fonctionne, `karim.tazi` est refusé
(le mot de passe l'était déjà). Deux comptes ne peuvent pas avoir le même nom à la casse près.
Les prix sont en dirhams (DH).

## Structure

```
Database/MarketPlaceDb.sql     Schéma SQL Server (Users, Categories, Listings, Orders, Messages) + catégories
Database/SeedImages/           Photos des annonces de démonstration (crédits : CREDITS.md)
market_place/
  Program.cs                   Création de la base, puis connexion -> fenêtre principale
  App.config                   Chaîne de connexion
  Models/Models.cs             Classes métier (User, Listing, Order, Message…)
  Data/                        Accès aux données en ADO.NET (requêtes paramétrées)
  Services/                    Authentification et hachage des mots de passe
  Data/DemoDataSeeder.cs       Vendeurs et annonces de démonstration (ajoutés une seule fois)
  Forms/                       Fenêtres WinForms (connexion, inscription, principale, annonce, messages, profil)
  Forms/ListingCard.cs         Carte d'annonce (photo, titre, prix) de l'onglet « Acheter »
```
