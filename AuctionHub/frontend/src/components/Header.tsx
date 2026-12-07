import {Link, useLocation} from 'react-router'

export function Header() {
	const {pathname} = useLocation()
	const isBrowse = pathname === '/'

	return (
		<header className='sticky top-0 z-20 w-full border-gray-200 border-b bg-white/95 backdrop-blur dark:border-gray-800 dark:bg-gray-950/95'>
			<div className='mx-auto flex max-w-6xl items-center justify-between px-4 py-3.5 sm:px-6'>
				<div className='flex items-center gap-6'>
					<Link
						className='font-bold text-gray-900 text-lg tracking-tight dark:text-white'
						to='/'
					>
						AuctionHub
					</Link>
					<nav aria-label='Primary' className='flex items-center gap-4 text-sm'>
						<Link
							className={`font-medium transition ${
								isBrowse
									? 'text-indigo-600 dark:text-indigo-400'
									: 'text-gray-600 hover:text-gray-900 dark:text-gray-400 dark:hover:text-white'
							}`}
							to='/'
						>
							Browse
						</Link>
					</nav>
				</div>

				<div className='flex items-center gap-2'>
					<button
						className='rounded-md border border-gray-300 px-3 py-1.5 font-medium text-gray-700 text-sm transition hover:bg-gray-50 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800'
						onClick={() => {}}
						type='button'
					>
						Log in
					</button>
					<button
						className='rounded-md bg-indigo-600 px-3 py-1.5 font-medium text-sm text-white transition hover:bg-indigo-700'
						onClick={() => {}}
						type='button'
					>
						Register
					</button>
				</div>
			</div>
		</header>
	)
}
