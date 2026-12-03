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
    /// Regras da progressão: carteira, carros, cores e itens comprados, o que está em uso,
    /// horário e cenário. C# puro, sem Unity; quem grava em disco é <see cref="SaveStore"/>.
    ///
    /// <see cref="Changed"/> avisa mudanças de escolha (carro, cor, item, compra, horário,
    /// idioma), não os pontos que entram a cada quadro; a carteira é lida direto por quem mostra.
    /// As opções (janela e volumes) avisam por <see cref="SettingsChanged"/>, à parte, porque
    /// mudam muitas vezes seguidas (ex.: arrastando o volume).
    /// </summary>
    public sealed class PlayerProgress
    {
        readonly SaveData data;

        public PlayerProgress(SaveData data = null)
        {
            this.data = Sanitize(data ?? new SaveData());
        }

        /// <summary>Carro, cor ou item escolhido ou comprado, horário, idioma ou tutorial concluído.</summary>
        public event Action Changed;

        /// <summary>Tamanho ou jeito da janela, ou um volume, mudou.</summary>
        public event Action SettingsChanged;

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
        public double PlaySeconds => data.playSeconds;
        public long BoostCount => data.boostCount;

        public int OwnedCarCount => data.ownedCars.Count;
        public int OwnedPaintCount => data.ownedPaints.Count;

        public int WindowScale => data.windowScale;
        public bool AlwaysOnTop => data.alwaysOnTop;
        public bool Borderless => data.borderless;

        /// <summary>Volume de 0 a 100.</summary>
        public int Volume(VolumeChannel channel)
        {
            switch (channel)
            {
                case VolumeChannel.Engine: return data.volumeEngine;
                case VolumeChannel.Effects: return data.volumeEffects;
                default: return data.volumeMaster;
            }
        }

        /// <summary>Quantos itens comprados há entre os das vagas dadas (os padrões não contam).</summary>
        public int OwnedItemCount(ItemSlot[] slots)
        {
            int count = 0;
            foreach (var key in data.ownedItems)
            {
                var item = ItemCatalog.Find(key);
                if (item != null && Array.IndexOf(slots, item.Slot) >= 0)
                    count++;
            }
            return count;
        }

        /// <summary>Carro em uso. Nulo antes do tutorial.</summary>
        public CarDefinition SelectedCar => CarCatalog.FindCar(data.selectedCarId);

        public PaintDefinition SelectedPaint => PaintFor(SelectedCar);

        public TimeOfDayMode TimeOfDay => TimeOfDayModes.Parse(data.timeOfDay);

        /// <summary>Cenário em uso (vale para todos os carros).</summary>
        public ItemDefinition SelectedScenery
            => ItemCatalog.Find(ItemSlot.Scenery, data.sceneryId) ?? ItemCatalog.DefaultFor(ItemSlot.Scenery);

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

        /// <summary>Os itens padrão são sempre liberados; os outros precisam ser comprados.</summary>
        public bool OwnsItem(ItemDefinition item) => item != null && (item.IsDefault || data.ownedItems.Contains(item.Key));

        /// <summary>Peça que o carro usa na vaga (a escolhida para ele ou a padrão). Para o cenário, o cenário em uso.</summary>
        public ItemDefinition ItemFor(CarDefinition car, ItemSlot slot)
        {
            if (slot == ItemSlot.Scenery)
                return SelectedScenery;

            if (car != null)
            {
                foreach (var choice in data.itemChoices)
                {
                    if (choice.carId != car.Id)
                        continue;
                    var item = ItemCatalog.Find(choice.itemKey);
                    if (item != null && item.Slot == slot)
                        return item;
                }
            }
            return ItemCatalog.DefaultFor(slot);
        }

        /// <summary>Como o carro está montado: cor e peças escolhidas para ele.</summary>
        public CarLoadout LoadoutFor(CarDefinition car)
        {
            if (car == null)
                return null;

            var loadout = new CarLoadout { Paint = PaintFor(car) };
            foreach (var slot in ItemCatalog.CarSlots)
                loadout[slot] = ItemFor(car, slot);
            return loadout;
        }

        /// <summary>Em uso agora: no carro atual (peças) ou no jogo (cenário).</summary>
        public bool IsInUse(ItemDefinition item) => item != null && ItemFor(SelectedCar, item.Slot) == item;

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

        /// <summary>
        /// Compra um item e já o usa: peças vão para o carro em uso, cenários passam a valer
        /// para o jogo todo.
        /// </summary>
        public PurchaseResult BuyItem(string key)
        {
            var item = ItemCatalog.Find(key);
            if (item == null || SelectedCar == null)
                return PurchaseResult.NotAllowed;
            if (OwnsItem(item))
                return PurchaseResult.AlreadyOwned;
            if (!CanAfford(item.Price))
                return PurchaseResult.NotEnoughPoints;

            data.wallet -= item.Price;
            data.ownedItems.Add(item.Key);
            Use(item);
            NotifyChanged();
            return PurchaseResult.Purchased;
        }

        /// <summary>Usa um item já liberado (no carro em uso, ou o cenário).</summary>
        public bool ApplyItem(string key)
        {
            var item = ItemCatalog.Find(key);
            if (item == null || SelectedCar == null || !OwnsItem(item))
                return false;
            if (IsInUse(item))
                return true;

            Use(item);
            NotifyChanged();
            return true;
        }

        public void SetTimeOfDay(TimeOfDayMode mode)
        {
            string id = TimeOfDayModes.ToId(mode);
            if (data.timeOfDay == id)
                return;

            data.timeOfDay = id;
            NotifyChanged();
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

        /// <summary>Tamanho da janela em %; vai para o tamanho permitido mais próximo.</summary>
        public void SetWindowScale(int percent)
        {
            int scale = GameSettings.SnapWindowScale(percent);
            if (data.windowScale == scale)
                return;

            data.windowScale = scale;
            NotifySettingsChanged();
        }

        public void SetAlwaysOnTop(bool value)
        {
            if (data.alwaysOnTop == value)
                return;

            data.alwaysOnTop = value;
            NotifySettingsChanged();
        }

        public void SetBorderless(bool value)
        {
            if (data.borderless == value)
                return;

            data.borderless = value;
            NotifySettingsChanged();
        }

        /// <param name="percent">De 0 a 100 (fora disso é limitado).</param>
        public void SetVolume(VolumeChannel channel, int percent)
        {
            percent = GameSettings.ClampVolume(percent);
            if (Volume(channel) == percent)
                return;

            switch (channel)
            {
                case VolumeChannel.Engine: data.volumeEngine = percent; break;
                case VolumeChannel.Effects: data.volumeEffects = percent; break;
                default: data.volumeMaster = percent; break;
            }
            NotifySettingsChanged();
        }

        /// <summary>Conta um turbo ativado (estatística). Ignorado antes do tutorial.</summary>
        public void RecordBoost()
        {
            if (!data.tutorialDone)
                return;

            data.boostCount++;
            IsDirty = true;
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
        /// inválidos, carro, peça ou cenário em uso que não foi comprado. Também atualiza
        /// saves de versões antigas (os campos que faltam ficam com o padrão).
        /// </summary>
        public static SaveData Sanitize(SaveData data)
        {
            data ??= new SaveData();

            // Save de antes das opções (versão 2 ou menor): opções padrão.
            if (data.version < 3)
            {
                data.windowScale = GameSettings.DefaultWindowScale;
                data.alwaysOnTop = false;
                data.borderless = false;
                data.volumeMaster = GameSettings.DefaultVolumeMaster;
                data.volumeEngine = GameSettings.DefaultVolumeEngine;
                data.volumeEffects = GameSettings.DefaultVolumeEffects;
                data.boostCount = 0;
            }
            data.version = SaveData.CurrentVersion;

            data.wallet = NonNegative(data.wallet);
            data.lifetimePoints = NonNegative(data.lifetimePoints);
            data.lifetimeKm = NonNegative(data.lifetimeKm);
            data.lifetimeKeystrokes = Math.Max(0, data.lifetimeKeystrokes);
            data.bestSpeedKmh = NonNegative(data.bestSpeedKmh);
            data.playSeconds = NonNegative(data.playSeconds);
            data.boostCount = Math.Max(0, data.boostCount);
            data.language ??= "";

            data.windowScale = GameSettings.SnapWindowScale(data.windowScale);
            data.volumeMaster = GameSettings.ClampVolume(data.volumeMaster);
            data.volumeEngine = GameSettings.ClampVolume(data.volumeEngine);
            data.volumeEffects = GameSettings.ClampVolume(data.volumeEffects);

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

            data.ownedItems = Distinct(data.ownedItems, key =>
            {
                var item = ItemCatalog.Find(key);
                return item != null && !item.IsDefault;
            });

            var itemChoices = new List<ItemChoice>();
            if (data.itemChoices != null)
            {
                foreach (var choice in data.itemChoices)
                {
                    var car = choice != null ? CarCatalog.FindCar(choice.carId) : null;
                    var item = choice != null ? ItemCatalog.Find(choice.itemKey) : null;
                    if (car == null || item == null || !item.IsCarPart || item.IsDefault)
                        continue;
                    if (!data.ownedItems.Contains(item.Key))
                        continue;
                    if (itemChoices.Exists(c => c.carId == car.Id && ItemCatalog.Find(c.itemKey).Slot == item.Slot))
                        continue;
                    itemChoices.Add(new ItemChoice { carId = car.Id, itemKey = item.Key });
                }
            }
            data.itemChoices = itemChoices;

            data.timeOfDay = TimeOfDayModes.ToId(TimeOfDayModes.Parse(data.timeOfDay));

            var scenery = ItemCatalog.Find(ItemSlot.Scenery, data.sceneryId);
            bool sceneryOk = scenery != null && (scenery.IsDefault || data.ownedItems.Contains(scenery.Key));
            data.sceneryId = sceneryOk ? scenery.Id : ItemCatalog.DefaultFor(ItemSlot.Scenery).Id;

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

        void Use(ItemDefinition item)
        {
            if (item.Slot == ItemSlot.Scenery)
            {
                data.sceneryId = item.Id;
                return;
            }

            string carId = SelectedCar.Id;
            data.itemChoices.RemoveAll(c => c.carId == carId && ItemCatalog.Find(c.itemKey)?.Slot == item.Slot);
            if (!item.IsDefault)
                data.itemChoices.Add(new ItemChoice { carId = carId, itemKey = item.Key });
        }

        void NotifyChanged()
        {
            IsDirty = true;
            Changed?.Invoke();
        }

        void NotifySettingsChanged()
        {
            IsDirty = true;
            SettingsChanged?.Invoke();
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
