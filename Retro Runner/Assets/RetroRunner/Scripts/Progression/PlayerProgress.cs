using System;
using System.Collections.Generic;

namespace RetroRunner.Progression
{
    public enum PurchaseResult
    {
        Purchased,
        AlreadyOwned,
        NotEnoughPoints,

        /// <summary>Item inexistente, ou compra fora de hora (antes de escolher o 1º carro).</summary>
        NotAllowed,
    }

    /// <summary>
    /// Regras da progressão: carteira, carros e cores comprados, carro e cor em uso.
    /// C# puro, sem Unity; quem grava em disco é <see cref="SaveStore"/>.
    ///
    /// <see cref="Changed"/> avisa mudanças de escolha (carro, cor, compra, idioma), não os
    /// pontos que entram a cada quadro; a carteira é lida direto por quem mostra.
    /// </summary>
    public sealed class PlayerProgress
    {
        readonly SaveData data;

        public PlayerProgress(SaveData data = null)
        {
            this.data = Sanitize(data ?? new SaveData());
        }

        /// <summary>Carro escolhido, comprado, cor aplicada, idioma ou tutorial concluído.</summary>
        public event Action Changed;

        /// <summary>Há algo que ainda não foi salvo.</summary>
        public bool IsDirty { get; private set; }

        /// <summary>Os dados atuais, para salvar. Não altere por fora.</summary>
        public SaveData Data => data;

        public double Wallet => data.wallet;

        /// <summary>Carteira arredondada para baixo: o que aparece na tela e o que dá para gastar.</summary>
        public long WalletPoints => (long)Math.Floor(data.wallet);

        public bool TutorialDone => data.tutorialDone;
        public string Language => data.language;
        public double BestSpeedKmh => data.bestSpeedKmh;
        public double LifetimePoints => data.lifetimePoints;
        public double LifetimeKm => data.lifetimeKm;
        public long LifetimeKeystrokes => data.lifetimeKeystrokes;

        /// <summary>Carro em uso. Nulo antes do tutorial.</summary>
        public CarDefinition SelectedCar => CarCatalog.FindCar(data.selectedCarId);

        public PaintDefinition SelectedPaint => PaintFor(SelectedCar);

        public void MarkSaved() => IsDirty = false;

        public bool OwnsCar(string carId) => data.ownedCars.Contains(carId);

        public bool OwnsPaint(string paintId) => data.ownedPaints.Contains(paintId);

        /// <summary>A cor de fábrica do carro é sempre liberada; as outras precisam ser compradas.</summary>
        public bool CanUsePaint(CarDefinition car, PaintDefinition paint)
            => car != null && paint != null && (paint.Id == car.DefaultPaintId || OwnsPaint(paint.Id));

        public bool CanAfford(long price) => WalletPoints >= price;

        /// <summary>Quantos pontos faltam para comprar algo (0 se já dá).</summary>
        public long Missing(long price) => Math.Max(0, price - WalletPoints);

        /// <summary>Cor que o carro usa: a escolhida para ele ou a de fábrica.</summary>
        public PaintDefinition PaintFor(CarDefinition car)
        {
            if (car == null)
                return null;

            foreach (var choice in data.paintChoices)
            {
                if (choice.carId == car.Id)
                    return CarCatalog.FindPaint(choice.paintId) ?? CarCatalog.FindPaint(car.DefaultPaintId);
            }
            return CarCatalog.FindPaint(car.DefaultPaintId);
        }

        /// <summary>Tutorial: ganha um dos carros iniciais. Só funciona uma vez.</summary>
        public bool ChooseFirstCar(string carId)
        {
            var car = CarCatalog.FindCar(carId);
            if (data.tutorialDone || car == null || !car.IsStarter)
                return false;

            AddUnique(data.ownedCars, car.Id);
            data.selectedCarId = car.Id;
            data.tutorialDone = true;
            NotifyChanged();
            return true;
        }

        /// <summary>Compra um carro e já passa a usá-lo.</summary>
        public PurchaseResult BuyCar(string carId)
        {
            var car = CarCatalog.FindCar(carId);
            if (car == null || !data.tutorialDone)
                return PurchaseResult.NotAllowed;
            if (OwnsCar(car.Id))
                return PurchaseResult.AlreadyOwned;
            if (!CanAfford(car.Price))
                return PurchaseResult.NotEnoughPoints;

            data.wallet -= car.Price;
            data.ownedCars.Add(car.Id);
            data.selectedCarId = car.Id;
            NotifyChanged();
            return PurchaseResult.Purchased;
        }

        public bool SelectCar(string carId)
        {
            if (!OwnsCar(carId))
                return false;
            if (data.selectedCarId == carId)
                return true;

            data.selectedCarId = carId;
            NotifyChanged();
            return true;
        }

        /// <summary>Compra uma cor e já a aplica no carro em uso.</summary>
        public PurchaseResult BuyPaint(string paintId)
        {
            var paint = CarCatalog.FindPaint(paintId);
            if (paint == null || SelectedCar == null)
                return PurchaseResult.NotAllowed;
            if (OwnsPaint(paint.Id))
                return PurchaseResult.AlreadyOwned;
            if (!CanAfford(paint.Price))
                return PurchaseResult.NotEnoughPoints;

            data.wallet -= paint.Price;
            data.ownedPaints.Add(paint.Id);
            SetPaintChoice(SelectedCar.Id, paint.Id);
            NotifyChanged();
            return PurchaseResult.Purchased;
        }

        /// <summary>Aplica no carro em uso uma cor já liberada para ele.</summary>
        public bool ApplyPaint(string paintId)
        {
            var car = SelectedCar;
            var paint = CarCatalog.FindPaint(paintId);
            if (!CanUsePaint(car, paint))
                return false;
            if (PaintFor(car) == paint)
                return true;

            SetPaintChoice(car.Id, paint.Id);
            NotifyChanged();
            return true;
        }

        /// <param name="language">Código do idioma, ou vazio para seguir o sistema.</param>
        public void SetLanguage(string language)
        {
            language ??= "";
            if (data.language == language)
                return;

            data.language = language;
            NotifyChanged();
        }

        /// <summary>
        /// Soma o que foi percorrido e ganho. Ignorado antes do tutorial: os pontos começam a
        /// contar com o primeiro carro escolhido.
        /// </summary>
        public void AddEarnings(double km, double points, long keystrokes, double speedKmh, double seconds)
        {
            if (!data.tutorialDone)
                return;

            if (IsUsable(km) && km > 0)
                data.lifetimeKm += km;
            if (IsUsable(points) && points > 0)
            {
                data.wallet += points;
                data.lifetimePoints += points;
            }
            if (keystrokes > 0)
                data.lifetimeKeystrokes += keystrokes;
            if (IsUsable(speedKmh) && speedKmh > data.bestSpeedKmh)
                data.bestSpeedKmh = speedKmh;
            if (IsUsable(seconds) && seconds > 0)
                data.playSeconds += seconds;

            IsDirty = true;
        }

        /// <summary>Atalho de teste: dá pontos sem precisar dirigir.</summary>
        public void AddPoints(double points)
        {
            if (!IsUsable(points))
                return;

            data.wallet = Math.Max(0, data.wallet + points);
            IsDirty = true;
        }

        /// <summary>
        /// Corrige um save vindo do disco: listas nulas, ids que não existem mais, números
        /// inválidos, carro selecionado que não foi comprado.
        /// </summary>
        public static SaveData Sanitize(SaveData data)
        {
            data ??= new SaveData();
            data.version = SaveData.CurrentVersion;

            data.wallet = NonNegative(data.wallet);
            data.lifetimePoints = NonNegative(data.lifetimePoints);
            data.lifetimeKm = NonNegative(data.lifetimeKm);
            data.lifetimeKeystrokes = Math.Max(0, data.lifetimeKeystrokes);
            data.bestSpeedKmh = NonNegative(data.bestSpeedKmh);
            data.playSeconds = NonNegative(data.playSeconds);
            data.language ??= "";

            data.ownedCars = Distinct(data.ownedCars, id => CarCatalog.FindCar(id) != null);
            data.ownedPaints = Distinct(data.ownedPaints, id => CarCatalog.FindPaint(id) != null);

            if (data.ownedCars.Count == 0)
            {
                data.tutorialDone = false;
                data.selectedCarId = "";
            }
            else
            {
                data.tutorialDone = true;
                if (!data.ownedCars.Contains(data.selectedCarId))
                    data.selectedCarId = data.ownedCars[0];
            }

            var choices = new List<PaintChoice>();
            if (data.paintChoices != null)
            {
                foreach (var choice in data.paintChoices)
                {
                    var car = choice != null ? CarCatalog.FindCar(choice.carId) : null;
                    var paint = choice != null ? CarCatalog.FindPaint(choice.paintId) : null;
                    if (car == null || paint == null || choices.Exists(c => c.carId == car.Id))
                        continue;
                    if (paint.Id != car.DefaultPaintId && !data.ownedPaints.Contains(paint.Id))
                        continue;
                    choices.Add(new PaintChoice { carId = car.Id, paintId = paint.Id });
                }
            }
            data.paintChoices = choices;

            return data;
        }

        void SetPaintChoice(string carId, string paintId)
        {
            foreach (var choice in data.paintChoices)
            {
                if (choice.carId == carId)
                {
                    choice.paintId = paintId;
                    return;
                }
            }
            data.paintChoices.Add(new PaintChoice { carId = carId, paintId = paintId });
        }

        void NotifyChanged()
        {
            IsDirty = true;
            Changed?.Invoke();
        }

        static void AddUnique(List<string> list, string value)
        {
            if (!list.Contains(value))
                list.Add(value);
        }

        static List<string> Distinct(List<string> source, Predicate<string> isValid)
        {
            var result = new List<string>();
            if (source == null)
                return result;
            foreach (var id in source)
            {
                if (!string.IsNullOrEmpty(id) && isValid(id) && !result.Contains(id))
                    result.Add(id);
            }
            return result;
        }

        static bool IsUsable(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        static double NonNegative(double value) => IsUsable(value) && value > 0 ? value : 0;
    }
}
