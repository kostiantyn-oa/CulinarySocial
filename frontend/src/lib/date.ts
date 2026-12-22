/** «21 грудня 2026 р.» */
export const formatDate = (iso: string) =>
  new Date(iso).toLocaleDateString('uk-UA', { day: 'numeric', month: 'long', year: 'numeric' })

/** «21 груд. 2026 р., 22:10» — для коментарів, де важлива послідовність */
export const formatDateTime = (iso: string) =>
  new Date(iso).toLocaleString('uk-UA', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' })
