export interface Product {id:number;name:string;cat:string;price:number;old?:number;tag?:string;tone:string;description:string;slug?:string;stockQuantity?:number;imageUrl?:string|null;}
export const PRODUCTS: Product[] = [
{id:1,name:'شمع دست‌ساز «عصر نارنج»',cat:'خانه',price:485000,old:620000,tag:'پرفروش',tone:'کرم و سفالی',description:'شمعی دست‌ساز با رایحه‌ای گرم و آرامش‌بخش؛ مناسب لحظه‌های مکث و خانه‌های دنج.'},
{id:2,name:'عطر جیبی «بعد از باران»',cat:'رایحه',price:690000,tag:'تازه رسیده',tone:'کهربایی',description:'رایحه‌ای سبک و دلنشین برای همراهی روزانه و لحظه‌های تازه.'},
{id:3,name:'کرم دست ابریشم',cat:'مراقبت',price:395000,tone:'عاجی',description:'بافت لطیف و جذب مناسب برای مراقبت روزانه از دست‌ها.'},
{id:4,name:'ماگ سرامیکی دست‌ساز',cat:'خانه',price:540000,tone:'سفالی',description:'ماگی با حس دست‌ساز و فرم ساده برای نوشیدنی‌های گرم روزانه.'},
{id:5,name:'روغن بدن شکوفه پرتقال',cat:'مراقبت',price:760000,old:890000,tag:'۱۵٪ تخفیف',tone:'طلایی',description:'روغن بدن با رایحه شکوفه پرتقال برای یک روتین مراقبت آرامش‌بخش.'},
{id:6,name:'دفتر یادداشت روزهای روشن',cat:'نوشت‌افزار',price:320000,tone:'آجری',description:'دفتر یادداشت خوش‌دست برای ثبت فکرها، برنامه‌ها و لحظه‌های خوب.'}
];
