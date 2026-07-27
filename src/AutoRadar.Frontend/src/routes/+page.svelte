<script lang="ts">
  import Navbar from '$lib/components/Navbar.svelte';
  import AuthModal from '$lib/components/AuthModal.svelte';
  import { authStore } from '$lib/stores/auth.svelte';

  let selectedBrand = $state('all');
  let maxPrice = $state(12000000);

  const mockListings = [
    {
      id: '1',
      title: 'Porsche Taycan 4S',
      year: 2021,
      mileage: 32000,
      price: 9450000,
      marketPrice: 10800000,
      priceDiffPct: -12.5,
      city: 'Москва',
      image: 'https://images.unsplash.com/photo-1614162692292-7ac56d7f7f1e?q=80&w=1000&auto=format&fit=crop',
      vinVerified: true,
      sourcesCount: 3,
      sources: ['Avito', 'Auto.ru', 'Drom'],
      dhash: 'a3f892c10b49e',
      score: 0.96
    },
    {
      id: '2',
      title: 'BMW M5 Competition (F90)',
      year: 2022,
      mileage: 18500,
      price: 13200000,
      marketPrice: 13400000,
      priceDiffPct: -1.5,
      city: 'Санкт-Петербург',
      image: 'https://images.unsplash.com/photo-1555215695-3004980ad54e?q=80&w=1000&auto=format&fit=crop',
      vinVerified: true,
      sourcesCount: 2,
      sources: ['Auto.ru', 'Avito'],
      dhash: 'c8120b49e89d1',
      score: 0.92
    },
    {
      id: '3',
      title: 'Audi RS6 Avant',
      year: 2023,
      mileage: 12000,
      price: 15800000,
      marketPrice: 17200000,
      priceDiffPct: -8.1,
      city: 'Казань',
      image: 'https://images.unsplash.com/photo-1603584173870-7f23fdae1b7a?q=80&w=1000&auto=format&fit=crop',
      vinVerified: true,
      sourcesCount: 3,
      sources: ['Auto.ru', 'Avito', 'Drom'],
      dhash: 'f940a0c42c808',
      score: 0.98
    }
  ];

  function formatPrice(val: number) {
    return new Intl.NumberFormat('ru-RU', { style: 'currency', currency: 'RUB', maximumFractionDigits: 0 }).format(val);
  }
</script>

<div class="min-h-screen bg-[#07090e] text-gray-100 flex flex-col font-sans selection:bg-indigo-500 selection:text-white">
  <!-- Navbar Header -->
  <Navbar />

  <!-- Hero Section -->
  <section class="relative pt-12 pb-20 px-6 overflow-hidden">
    <!-- Ambient glowing backgrounds -->
    <div class="absolute top-1/4 left-1/2 -translate-x-1/2 -translate-y-1/2 w-[600px] h-[350px] bg-gradient-to-tr from-indigo-600/20 to-cyan-500/20 rounded-full blur-[120px] pointer-events-none"></div>

    <div class="max-w-6xl mx-auto text-center relative z-10">
      <div class="inline-flex items-center gap-2 px-3.5 py-1.5 rounded-full bg-white/5 border border-white/10 text-xs font-mono text-cyan-300 mb-6 backdrop-blur-md shadow-inner">
        <span class="w-2 h-2 rounded-full bg-cyan-400 animate-pulse"></span>
        <span>AutoRadar Spec v5.0 Active</span>
      </div>

      <h1 class="text-4xl md:text-6xl font-extrabold tracking-tight text-white leading-tight mb-6">
        Умный агрегатор авто с <br class="hidden md:inline"/>
        <span class="gradient-text">ИИ-дедупликацией & Аналитикой цен</span>
      </h1>

      <p class="max-w-2xl mx-auto text-gray-400 text-sm md:text-base mb-10 leading-relaxed">
        Единый поток объявлений с Auto.ru, Авито и Дром. Алгоритм <span class="text-indigo-300 font-mono">D-Hash</span> автоматически объединяет дубликаты, а движок <span class="text-emerald-300 font-mono">IQR</span> рассчитывает честную рыночную цену.
      </p>

      <!-- Search & Filters Bar -->
      <div class="max-w-4xl mx-auto glass-panel rounded-2xl p-4 md:p-6 border border-white/10 shadow-2xl">
        <div class="grid grid-cols-1 md:grid-cols-4 gap-4">
          <div>
            <label for="filter-brand" class="block text-left text-xs font-semibold text-gray-400 mb-1.5 uppercase tracking-wider">Марка авто</label>
            <select id="filter-brand" bind:value={selectedBrand} class="w-full bg-white/5 border border-white/10 rounded-xl px-3.5 py-2.5 text-sm text-white focus:outline-none focus:border-indigo-500">
              <option value="all">Все марки</option>
              <option value="porsche">Porsche</option>
              <option value="bmw">BMW</option>
              <option value="audi">Audi</option>
            </select>
          </div>

          <div>
            <label for="filter-price" class="block text-left text-xs font-semibold text-gray-400 mb-1.5 uppercase tracking-wider">До цены: {formatPrice(maxPrice)}</label>
            <input id="filter-price" type="range" min="3000000" max="25000000" step="500000" bind:value={maxPrice} class="w-full accent-indigo-500 py-3" />
          </div>

          <div>
            <label for="filter-bucket" class="block text-left text-xs font-semibold text-gray-400 mb-1.5 uppercase tracking-wider">Mileage Bucket</label>
            <select id="filter-bucket" class="w-full bg-white/5 border border-white/10 rounded-xl px-3.5 py-2.5 text-sm text-gray-300 focus:outline-none focus:border-indigo-500">
              <option>До 20 000 км (Bucket 1)</option>
              <option>До 50 000 км (Bucket 2)</option>
              <option>Все категории</option>
            </select>
          </div>

          <div class="flex items-end">
            <button class="w-full py-2.5 rounded-xl font-semibold text-sm text-white bg-indigo-600 hover:bg-indigo-500 transition-all shadow-lg shadow-indigo-600/30 flex items-center justify-center gap-2">
              <span>🔍</span> Найти авто
            </button>
          </div>
        </div>
      </div>
    </div>
  </section>

  <!-- Open Catalog Section -->
  <section id="listings" class="max-w-7xl mx-auto px-6 py-12 flex-1 w-full">
    <div class="flex items-center justify-between mb-8">
      <div>
        <h2 class="text-2xl font-bold text-white">Актуальные предложения</h2>
        <p class="text-xs text-gray-400 mt-1">Открытый просмотр каталога без обязательной авторизации</p>
      </div>

      <div class="flex items-center gap-2 text-xs font-mono text-gray-400 bg-white/5 px-3 py-1.5 rounded-xl border border-white/5">
        <span>Сортировка:</span>
        <span class="text-indigo-400 font-semibold">По выгоде (IQR)</span>
      </div>
    </div>

    <!-- Cards Grid -->
    <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
      {#each mockListings as car}
        <div class="glass-card rounded-2xl overflow-hidden group flex flex-col">
          <!-- Card Image & Badges -->
          <div class="relative h-52 overflow-hidden bg-gray-900">
            <img 
              src={car.image} 
              alt={car.title} 
              class="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500" />
            
            <!-- Badges -->
            <div class="absolute top-3 left-3 flex flex-wrap gap-2">
              {#if car.vinVerified}
                <span class="px-2.5 py-1 rounded-lg bg-emerald-500/80 backdrop-blur-md text-white font-semibold text-[11px] flex items-center gap-1 shadow-md">
                  <span>✓</span> VIN Проверен
                </span>
              {/if}
              <span class="px-2.5 py-1 rounded-lg bg-indigo-600/80 backdrop-blur-md text-white font-mono text-[11px] shadow-md">
                Match Score: {(car.score * 100).toFixed(0)}%
              </span>
            </div>

            <!-- Price diff tag -->
            <div class="absolute bottom-3 right-3 px-2.5 py-1 rounded-lg bg-black/80 backdrop-blur-md text-emerald-400 font-mono font-bold text-xs border border-emerald-500/30">
              {car.priceDiffPct}% от рынка
            </div>
          </div>

          <!-- Card Info Body -->
          <div class="p-5 flex-1 flex flex-col justify-between">
            <div>
              <div class="flex items-center justify-between text-xs text-gray-400 mb-1">
                <span>{car.year} г. • {car.mileage.toLocaleString('ru-RU')} км</span>
                <span>📍 {car.city}</span>
              </div>
              
              <h3 class="text-lg font-bold text-white group-hover:text-indigo-400 transition-colors mb-3">
                {car.title}
              </h3>

              <div class="flex items-baseline gap-2 mb-4">
                <span class="text-2xl font-extrabold text-white">{formatPrice(car.price)}</span>
                <span class="text-xs text-gray-500 line-through font-mono">{formatPrice(car.marketPrice)}</span>
              </div>
            </div>

            <!-- Smart Engine Tech Specs -->
            <div class="pt-4 border-t border-white/5 space-y-2 text-[11px] text-gray-400">
              <div class="flex items-center justify-between">
                <span class="flex items-center gap-1">
                  <span class="text-cyan-400">🔗</span> Источники ({car.sourcesCount}):
                </span>
                <div class="flex gap-1">
                  {#each car.sources as src}
                    <span class="px-1.5 py-0.5 rounded bg-white/5 text-gray-300 font-mono">{src}</span>
                  {/each}
                </div>
              </div>

              <div class="flex items-center justify-between font-mono text-[10px]">
                <span class="text-gray-500">Perceptual D-Hash:</span>
                <span class="text-indigo-300 bg-indigo-500/10 px-1.5 py-0.5 rounded">{car.dhash}</span>
              </div>
            </div>
          </div>
        </div>
      {/each}
    </div>
  </section>

  <!-- Footer -->
  <footer class="border-t border-white/10 py-8 px-6 text-center text-xs text-gray-500">
    <div class="max-w-7xl mx-auto flex flex-col md:flex-row items-center justify-between gap-4">
      <div class="flex items-center gap-2">
        <span class="font-bold text-white">AutoRadar System</span>
        <span>• C# FastEndpoints REPR + SvelteKit 2 BFF</span>
      </div>
      <div>
        © 2026 AutoRadar. Все права защищены.
      </div>
    </div>
  </footer>

  <!-- Auth Modal -->
  <AuthModal />
</div>
