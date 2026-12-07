import {keepPreviousData, useQuery} from '@tanstack/react-query'
import {useState} from 'react'
import {
	type AuctionCategory,
	type AuctionState,
	type AuctionType,
	getAuctions
} from '@/api/auctions'
import {Auction} from '@/components/Auction'
import {Head} from '@/components/Head'
import {LoadingOrError} from '@/components/LoadingOrError'

const CATEGORIES: AuctionCategory[] = [
	'COLLECTIBLES',
	'VEHICLES',
	'ELECTRONICS',
	'HOME',
	'EQUIPMENT',
	'OTHER'
]
const TYPES: AuctionType[] = ['ASCENDING', 'DESCENDING', 'SEALED']
const STATES: AuctionState[] = ['ACTIVE', 'SCHEDULED', 'ENDED', 'CANCELLED']
const PAGE_SIZE = 6

export function Gallery() {
	const [q, setQ] = useState('')
	const [category, setCategory] = useState<AuctionCategory | ''>('')
	const [type, setType] = useState<AuctionType | ''>('')
	const [state, setState] = useState<AuctionState | ''>('')
	const [cursorStack, setCursorStack] = useState<(string | null)[]>([null])

	const currentCursor = cursorStack[cursorStack.length - 1] ?? null
	const pageNumber = cursorStack.length

	function resetPagination() {
		setCursorStack([null])
	}

	const {isPending, isError, error, data} = useQuery({
		queryKey: ['auctions', {q, category, type, state, cursor: currentCursor, limit: PAGE_SIZE}],
		queryFn: () =>
			getAuctions({
				q,
				category,
				type,
				state,
				cursor: currentCursor,
				limit: PAGE_SIZE
			}),
		placeholderData: keepPreviousData
	})

	if (isError) {
		return <LoadingOrError error={error as Error} />
	}

	return (
		<>
			<Head title='AuctionHub — Auctions' />
			<div className='mx-auto max-w-6xl px-4 py-8 sm:px-6'>
				{/* Filter bar stays mounted unconditionally so the input never loses focus */}
				<div className='mb-6 grid gap-3 sm:grid-cols-4'>
					<input
						type='search'
						maxLength={100}
						value={q}
						onChange={e => {
							setQ(e.target.value)
							resetPagination()
						}}
						placeholder='Search auctions...'
						className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none dark:border-gray-700 dark:bg-gray-900'
					/>
					<select
						value={category}
						onChange={e => {
							setCategory(e.target.value as AuctionCategory | '')
							resetPagination()
						}}
						aria-label='Filter by category'
						className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-900'
					>
						<option value=''>All categories</option>
						{CATEGORIES.map(c => (
							<option key={c} value={c}>
								{c}
							</option>
						))}
					</select>
					<select
						value={type}
						onChange={e => {
							setType(e.target.value as AuctionType | '')
							resetPagination()
						}}
						aria-label='Filter by mechanism'
						className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-900'
					>
						<option value=''>All mechanisms</option>
						{TYPES.map(t => (
							<option key={t} value={t}>
								{t}
							</option>
						))}
					</select>
					<select
						value={state}
						onChange={e => {
							setState(e.target.value as AuctionState | '')
							resetPagination()
						}}
						aria-label='Filter by state'
						className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-900'
					>
						<option value=''>All public states</option>
						{STATES.map(s => (
							<option key={s} value={s}>
								{s}
							</option>
						))}
					</select>
				</div>

				{isPending && !data ? (
					<LoadingOrError />
				) : data.items.length === 0 ? (
					<div className='rounded-lg border border-dashed border-gray-300 py-16 text-center text-sm text-gray-500 dark:border-gray-700'>
						No auctions match your filters.
					</div>
				) : (
					<>
						<div className='grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3'>
							{data.items.map(auction => (
								<Auction key={auction.id} auction={auction} />
							))}
						</div>

						<nav
							aria-label='Pagination'
							className='mt-8 flex items-center justify-between border-t border-gray-200 pt-4 dark:border-gray-800'
						>
							<button
								type='button'
								disabled={pageNumber <= 1}
								onClick={() => {
									window.scrollTo(0, 0)
									setCursorStack(prev => prev.slice(0, -1))
								}}
								className='rounded-md border border-gray-300 px-3.5 py-1.5 text-sm font-medium text-gray-700 transition hover:bg-gray-50 disabled:cursor-not-allowed disabled:opacity-40 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800'
							>
								Previous
							</button>

							<span className='text-sm text-gray-600 dark:text-gray-400'>
								Page {pageNumber}
							</span>

							<button
								type='button'
								disabled={!data.nextCursor}
								onClick={() => {
									if (!data.nextCursor) return
									window.scrollTo(0, 0)
									setCursorStack(prev => [...prev, data.nextCursor])
								}}
								className='rounded-md border border-gray-300 px-3.5 py-1.5 text-sm font-medium text-gray-700 transition hover:bg-gray-50 disabled:cursor-not-allowed disabled:opacity-40 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800'
							>
								Next
							</button>
						</nav>
					</>
				)}
			</div>
		</>
	)
}
