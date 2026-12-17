using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using market_place.Models;
using market_place.Services;

namespace market_place.Data
{
    /// <summary>
    /// Ajoute au premier lancement quelques vendeurs marocains et leurs annonces (avec photos),
    /// pour que la place de marché ne soit pas vide. Chaque utilisateur n'est créé que s'il
    /// n'existe pas encore : on peut relancer l'application sans créer de doublons.
    /// Photos : Database\SeedImages (Wikimedia Commons, voir CREDITS.md dans ce dossier).
    /// </summary>
    public static class DemoDataSeeder
    {
        /// <summary>Mot de passe commun des comptes de démonstration (sensible à la casse).</summary>
        public const string DemoPassword = "Maroc2026!";

        private class DemoListing
        {
            public string Category, Title, Description, Condition, Image;
            public decimal Price;
            public int Quantity = 1;
        }

        private class DemoUser
        {
            public string UserName, Email, FullName, Phone, City;
            public DemoListing[] Listings;
        }

        private static readonly DemoUser[] Users =
        {
            new DemoUser
            {
                UserName = "Youssef.ElAmrani", Email = "youssef.elamrani@example.ma",
                FullName = "Youssef El Amrani", Phone = "0661 23 45 67", City = "Casablanca",
                Listings = new[]
                {
                    new DemoListing
                    {
                        Category = "Téléphones", Title = "iPhone 13 Pro 256 Go vert alpin", Price = 6200m,
                        Condition = "Comme neuf", Image = "iphone.jpg",
                        Description = "iPhone 13 Pro 256 Go, couleur vert alpin. Batterie à 89 %, aucune rayure, " +
                                      "toujours utilisé avec coque et verre trempé. Livré avec la boîte et le câble. " +
                                      "Remise en main propre à Casablanca (Maârif) ou envoi par Amana."
                    },
                    new DemoListing
                    {
                        Category = "Informatique", Title = "PC portable Lenovo 15,6\" Core i5 8 Go", Price = 3400m,
                        Condition = "Occasion", Image = "laptop.jpg",
                        Description = "Lenovo 15,6 pouces, Intel Core i5, 8 Go de RAM, SSD 256 Go. Idéal pour les études " +
                                      "et la bureautique. Clavier AZERTY, chargeur d'origine fourni."
                    },
                    new DemoListing
                    {
                        Category = "Jeux & Jouets", Title = "PlayStation 5 édition standard + manette", Price = 5300m,
                        Condition = "Comme neuf", Image = "ps5.jpg",
                        Description = "PS5 avec lecteur de disque, une manette DualSense et tous les câbles. " +
                                      "Achetée il y a un an, très peu servie. Possibilité d'ajouter 2 jeux."
                    }
                }
            },
            new DemoUser
            {
                UserName = "FatimaZahra.Bennani", Email = "fz.bennani@example.ma",
                FullName = "Fatima Zahra Bennani", Phone = "0677 89 01 23", City = "Rabat",
                Listings = new[]
                {
                    new DemoListing
                    {
                        Category = "Vêtements", Title = "Caftan en velours brodé main (taille 40)", Price = 2800m,
                        Condition = "Comme neuf", Image = "caftan.jpg",
                        Description = "Caftan bordeaux en velours avec broderie dorée faite à la main (sfifa et aakad). " +
                                      "Porté une seule fois pour un mariage. Taille 40, retouches possibles."
                    },
                    new DemoListing
                    {
                        Category = "Maison & Jardin", Title = "Service à thé marocain : théière + 6 verres + plateau", Price = 450m,
                        Condition = "Neuf", Image = "tea.jpg", Quantity = 4,
                        Description = "Service à thé complet : théière en métal argenté, plateau ciselé et 6 verres décorés. " +
                                      "Parfait comme cadeau. Plusieurs coloris disponibles."
                    },
                    new DemoListing
                    {
                        Category = "Vêtements", Title = "Djellaba rayée traditionnelle pour homme", Price = 650m,
                        Condition = "Neuf", Image = "djellaba.jpg", Quantity = 2,
                        Description = "Djellaba en laine à rayures noires et blanches, avec capuche. " +
                                      "Tailles M et L disponibles. Confection artisanale à Salé."
                    }
                }
            },
            new DemoUser
            {
                UserName = "Karim.Tazi", Email = "karim.tazi@example.ma",
                FullName = "Karim Tazi", Phone = "0662 45 67 89", City = "Marrakech",
                Listings = new[]
                {
                    new DemoListing
                    {
                        Category = "Maison & Jardin", Title = "Tapis berbère kilim fait main 2 x 3 m", Price = 3500m,
                        Condition = "Neuf", Image = "tapis.jpg",
                        Description = "Kilim berbère tissé à la main dans le Haut Atlas, laine naturelle, motifs losanges " +
                                      "rouges et roses. Dimensions 2 x 3 m. Livraison possible dans tout le Maroc."
                    },
                    new DemoListing
                    {
                        Category = "Vêtements", Title = "Babouches en cuir artisanales (toutes pointures)", Price = 150m,
                        Condition = "Neuf", Image = "babouches.jpg", Quantity = 25,
                        Description = "Babouches en cuir de chèvre fabriquées dans la médina de Marrakech. " +
                                      "Pointures 36 à 45, nombreuses couleurs. Prix à la paire."
                    },
                    new DemoListing
                    {
                        Category = "Véhicules", Title = "Dacia Logan 1.0 SCe 2022 - 38 000 km", Price = 128000m,
                        Condition = "Occasion", Image = "dacia.jpg",
                        Description = "Dacia Logan essence, première main, 38 000 km, entretien chez le concessionnaire, " +
                                      "vignette et assurance à jour. Dédouanée, aucun accident."
                    }
                }
            },
            new DemoUser
            {
                UserName = "Salma.Idrissi", Email = "salma.idrissi@example.ma",
                FullName = "Salma Idrissi", Phone = "0655 11 22 33", City = "Fès",
                Listings = new[]
                {
                    new DemoListing
                    {
                        Category = "Maison & Jardin", Title = "Tajines décorés en céramique de Safi", Price = 220m,
                        Condition = "Neuf", Image = "tajine.jpg", Quantity = 10,
                        Description = "Tajines en terre cuite peints à la main, utilisables pour la cuisson et la décoration. " +
                                      "Diamètre 30 cm. Plusieurs motifs et couleurs."
                    },
                    new DemoListing
                    {
                        Category = "Sport & Loisirs", Title = "VTT aluminium 26\" freins à disque", Price = 1900m,
                        Condition = "Occasion", Image = "velo.jpg",
                        Description = "VTT cadre aluminium taille M, roues 26 pouces, 24 vitesses, freins à disque, " +
                                      "fourche suspendue. Bien entretenu, pneus récents."
                    }
                }
            }
        };

        public static void EnsureSeeded()
        {
            var users = new UserRepository();
            var listings = new ListingRepository();
            Dictionary<string, int> categories = new CategoryRepository().GetAll()
                .ToDictionary(c => c.Name, c => c.Id, StringComparer.OrdinalIgnoreCase);
            string imageDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Database", "SeedImages");

            foreach (DemoUser d in Users)
            {
                if (users.UserNameExists(d.UserName) || users.EmailExists(d.Email)) continue;

                int userId = users.Create(new User
                {
                    UserName = d.UserName,
                    Email = d.Email,
                    PasswordHash = PasswordHasher.Hash(DemoPassword),
                    FullName = d.FullName,
                    Phone = d.Phone,
                    City = d.City
                });

                foreach (DemoListing l in d.Listings)
                {
                    int categoryId;
                    if (!categories.TryGetValue(l.Category, out categoryId) &&
                        !categories.TryGetValue("Autres", out categoryId))
                        continue;

                    string imagePath = Path.Combine(imageDir, l.Image);
                    listings.Create(new Listing
                    {
                        SellerId = userId,
                        CategoryId = categoryId,
                        Title = l.Title,
                        Description = l.Description,
                        Price = l.Price,
                        Quantity = l.Quantity,
                        Condition = l.Condition,
                        City = d.City,
                        Image = File.Exists(imagePath) ? File.ReadAllBytes(imagePath) : null
                    });
                }
            }
        }
    }
}
