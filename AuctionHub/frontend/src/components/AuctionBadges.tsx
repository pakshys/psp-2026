import type {AuctionState, AuctionType} from '@/api/auctions'

const STATE_STYLES: Record<AuctionState, string> = {
	ACTIVE:
		'bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300',
	SCHEDULED:
		'bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300',
	ENDED: 'bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-300',
	CANCELLED: 'bg-rose-100 text-rose-800 dark:bg-rose-950 dark:text-rose-300',
	DRAFT: 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-300'
}

interface Properties {
	type: AuctionType
	state: AuctionState
}

export function AuctionBadges({type, state}: Properties) {
	return (
		<div className='flex items-center gap-1.5'>
			<span className='rounded bg-black/75 px-2 py-0.5 font-semibold text-[11px] text-white tracking-wide'>
				{type}
			</span>
			<span
				className={`rounded px-2 py-0.5 font-semibold text-[11px] ${STATE_STYLES[state]}`}
			>
				{state}
			</span>
		</div>
	)
}
