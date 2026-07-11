                        array_push(GAME_STATS.items_eaten, {
                            item: self.live_item.pretty_print(),
                            day: total_days(),
                            hour: CLOCK.hour(),
                            minute: CLOCK.minute(),
                        });
